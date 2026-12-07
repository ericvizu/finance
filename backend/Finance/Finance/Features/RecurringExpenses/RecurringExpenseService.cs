using Finance.Entities;
using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Features.Categories;
using Finance.Features.Expenses;
using Finance.Shared;

namespace Finance.Features.RecurringExpenses;

public class RecurringExpenseService : IRecurringExpenseService
{
    private readonly IRecurringExpenseRepository _repository;
    private readonly IAccountRepository _accountRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IExpenseRepository _expenseRepository;
    private readonly TimeProvider _timeProvider;

    public RecurringExpenseService(
        IRecurringExpenseRepository repository,
        IAccountRepository accountRepository,
        ICategoryRepository categoryRepository,
        IExpenseRepository expenseRepository,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _accountRepository = accountRepository;
        _categoryRepository = categoryRepository;
        _expenseRepository = expenseRepository;
        _timeProvider = timeProvider;
    }

    // Generates every month still missing up to the current one: each becomes a regular expense on its day,
    // with the recurring expense's amount, account and category, which the user can then adjust. Each month is
    // generated once (LastGeneratedMonth), so calling it again creates nothing and a deleted month doesn't come
    // back. It all runs in one transaction under a per-user lock, so two tabs opening at once don't generate twice
    public async Task<GenerateRecurringExpensesResponse> GenerateAsync(Guid userId)
    {
        await using var transaction = await _repository.BeginGenerationAsync(userId);

        var current = CurrentMonth();
        var generated = new List<(RecurringExpense Recurring, DateOnly Month, Expense Expense)>();

        foreach (var recurring in await _repository.GetPendingAsync(userId, current))
        {
            var from = recurring.LastGeneratedMonth?.AddMonths(1) ?? recurring.StartMonth;
            var to = recurring.EndMonth is { } end && end < current ? end : current;

            for (var month = from; month <= to; month = month.AddMonths(1))
            {
                var expense = new Expense
                {
                    UserId = userId,
                    AccountId = recurring.AccountId,
                    CategoryId = recurring.CategoryId,
                    Amount = recurring.Amount,
                    Date = DayIn(month, recurring.DayOfMonth),
                    Description = recurring.Description,
                    RecurringExpenseId = recurring.Id,
                };
                _expenseRepository.Add(expense);
                generated.Add((recurring, month, expense));
            }

            if (from <= to)
            {
                recurring.LastGeneratedMonth = to;
            }
        }

        await _repository.SaveChangesAsync();
        await transaction.CommitAsync();

        // Built after saving: a new expense only has its id then
        var items = generated
            .Select(g => new GeneratedRecurringExpenseResponse(
                g.Recurring.Id, g.Recurring.Description, g.Month.Year, g.Month.Month, g.Expense.Id, g.Expense.Amount))
            .ToList();
        return new GenerateRecurringExpensesResponse(items.Count, items);
    }

    // Day of the month, or its last day when the month is shorter (31 -> 28 in February)
    private static DateOnly DayIn(DateOnly month, int day) =>
        new(month.Year, month.Month, Math.Min(day, DateTime.DaysInMonth(month.Year, month.Month)));

    public async Task<RecurringExpenseResponse> CreateAsync(SaveRecurringExpenseRequest request, Guid userId)
    {
        var recurring = new RecurringExpense { UserId = userId };
        await ApplyAsync(recurring, request, userId);

        _repository.Add(recurring);
        await _repository.SaveChangesAsync();
        return MapToResponse(recurring);
    }

    public async Task<IReadOnlyList<RecurringExpenseResponse>> GetAllAsync(Guid userId)
    {
        var list = await _repository.GetAllByUserIdAsync(userId);
        return list.Select(MapToResponse).ToList();
    }

    public async Task<RecurringExpenseResponse?> GetByIdAsync(Guid id, Guid userId)
    {
        var recurring = await _repository.GetByIdAsync(id, userId);
        return recurring == null ? null : MapToResponse(recurring);
    }

    // Changes apply to the months not generated yet; what was generated stays as it is
    // (a generated month is changed in the expense itself)
    public async Task<RecurringExpenseResponse> UpdateByIdAsync(Guid id, SaveRecurringExpenseRequest request, Guid userId)
    {
        var recurring = await _repository.GetByIdAsync(id, userId)
            ?? throw new NotFoundException("Recurring expense not found.");

        await ApplyAsync(recurring, request, userId);
        recurring.UpdatedAt = DateTime.UtcNow;

        await _repository.SaveChangesAsync();
        return MapToResponse(recurring);
    }

    // The expenses already generated are kept (they are history)
    public async Task<bool> DeleteByIdAsync(Guid id, Guid userId)
    {
        var recurring = await _repository.GetByIdAsync(id, userId);
        if (recurring is null)
        {
            return false;
        }

        _repository.Remove(recurring);
        return await _repository.SaveChangesAsync();
    }

    // Validates the fields and copies them to the entity. Invalid account, category or months
    // -> ArgumentException -> 400 via GlobalExceptionHandler
    // DTO value types are nullable only so [Required] can reject missing fields;
    // the request is validated before reaching the service, so `!.Value` is safe here
    private async Task ApplyAsync(RecurringExpense recurring, SaveRecurringExpenseRequest request, Guid userId)
    {
        var start = FirstDay(request.StartMonth!.Value);
        var end = request.EndMonth.HasValue ? FirstDay(request.EndMonth.Value) : (DateOnly?)null;
        if (end < start)
        {
            throw new ArgumentException("End month cannot be earlier than start month.");
        }

        _ = await _accountRepository.GetByIdAsync(request.AccountId!.Value, userId)
            ?? throw new ArgumentException("Account not found.");

        if (request.CategoryId is { } categoryId)
        {
            var category = await _categoryRepository.GetByIdAsync(categoryId, userId)
                ?? throw new ArgumentException("Category not found.");
            if (category.Type != CategoryType.Expense)
            {
                throw new ArgumentException("Category must be of type Expense.");
            }
        }

        recurring.Description = request.Description.Trim();
        recurring.Amount = request.Amount!.Value;
        recurring.DayOfMonth = request.DayOfMonth!.Value;
        recurring.AccountId = request.AccountId!.Value;
        recurring.CategoryId = request.CategoryId;
        recurring.StartMonth = start;
        recurring.EndMonth = end;
    }

    private static DateOnly FirstDay(DateOnly date) => new(date.Year, date.Month, 1);

    // The month in Brasília time, not the server's (UTC in Docker): at 21h of the last day it's still that month
    private DateOnly CurrentMonth() => FirstDay(BrasiliaClock.Today(_timeProvider));

    private RecurringExpenseResponse MapToResponse(RecurringExpense recurring)
    {
        return new RecurringExpenseResponse(
            recurring.Id,
            recurring.Description,
            recurring.Amount,
            recurring.DayOfMonth,
            recurring.AccountId,
            recurring.CategoryId,
            recurring.StartMonth,
            recurring.EndMonth,
            recurring.LastGeneratedMonth,
            recurring.EndMonth == null || recurring.EndMonth >= CurrentMonth(),
            recurring.CreatedAt
        );
    }
}
