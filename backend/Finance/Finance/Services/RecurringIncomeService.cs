using Finance.DTOs.RecurringIncome;
using Finance.Entities;
using Finance.Enums;
using Finance.Exceptions;
using Finance.Interfaces;

namespace Finance.Services;

public class RecurringIncomeService : IRecurringIncomeService
{
    private readonly IRecurringIncomeRepository _repository;
    private readonly IAccountRepository _accountRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly ISalaryRepository _salaryRepository;
    private readonly TimeProvider _timeProvider;

    public RecurringIncomeService(
        IRecurringIncomeRepository repository,
        IAccountRepository accountRepository,
        ICategoryRepository categoryRepository,
        ISalaryRepository salaryRepository,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _accountRepository = accountRepository;
        _categoryRepository = categoryRepository;
        _salaryRepository = salaryRepository;
        _timeProvider = timeProvider;
    }

    // DTO value types are nullable only so [Required] can reject missing fields;
    // the request is validated before reaching the service, so `!.Value` is safe here
    public async Task<RecurringIncomeResponse> CreateAsync(CreateRecurringIncomeRequest request, Guid userId)
    {
        var recurring = new RecurringIncome { UserId = userId };
        await ApplyAsync(recurring, request.Description, request.Amount, request.DayOfMonth!.Value,
            request.AccountId!.Value, request.CategoryId, request.SalaryId, request.StartMonth!.Value,
            request.EndMonth, userId);

        _repository.Add(recurring);
        await _repository.SaveChangesAsync();
        return MapToResponse(recurring);
    }

    public async Task<IReadOnlyList<RecurringIncomeResponse>> GetAllAsync(Guid userId)
    {
        var list = await _repository.GetAllByUserIdAsync(userId);
        return list.Select(MapToResponse).ToList();
    }

    public async Task<RecurringIncomeResponse?> GetByIdAsync(Guid id, Guid userId)
    {
        var recurring = await _repository.GetByIdAsync(id, userId);
        return recurring == null ? null : MapToResponse(recurring);
    }

    // Changes apply to the months not generated yet; what was generated stays as it is
    public async Task<RecurringIncomeResponse> UpdateByIdAsync(Guid id, UpdateRecurringIncomeRequest request, Guid userId)
    {
        var recurring = await _repository.GetByIdAsync(id, userId)
            ?? throw new NotFoundException("Recurring income not found.");

        await ApplyAsync(recurring, request.Description, request.Amount, request.DayOfMonth!.Value,
            request.AccountId!.Value, request.CategoryId, request.SalaryId, request.StartMonth!.Value,
            request.EndMonth, userId);
        recurring.UpdatedAt = DateTime.UtcNow;

        await _repository.SaveChangesAsync();
        return MapToResponse(recurring);
    }

    // The incomes and payslips already generated are kept (they are history)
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

    // Validates the fields and copies them to the entity. Invalid account, category, salary or months
    // -> ArgumentException -> 400; a second recurring income for the same salary -> ConflictException -> 409
    private async Task ApplyAsync(RecurringIncome recurring, string description, decimal? amount, int dayOfMonth,
        Guid accountId, Guid? categoryId, Guid? salaryId, DateOnly startMonth, DateOnly? endMonth, Guid userId)
    {
        var start = FirstDay(startMonth);
        var end = endMonth.HasValue ? FirstDay(endMonth.Value) : (DateOnly?)null;
        if (end < start)
        {
            throw new ArgumentException("End month cannot be earlier than start month.");
        }

        var account = await _accountRepository.GetByIdAsync(accountId, userId)
            ?? throw new ArgumentException("Account not found.");

        await EnsureValidCategoryAsync(categoryId, userId);

        Salary? salary = null;
        if (salaryId.HasValue)
        {
            salary = await _salaryRepository.GetByIdAsync(salaryId.Value, userId)
                ?? throw new ArgumentException("Salary not found.");

            // The amount of a salary comes from its payslip, received like any payslip (never in a Person account)
            if (amount.HasValue)
            {
                throw new ArgumentException("A recurring income linked to a salary has no amount: the payslip computes the net.");
            }

            if (account.Type == AccountType.Person)
            {
                throw new ArgumentException("The net can't be received in a Person account.");
            }

            if (await _repository.ExistsForSalaryAsync(salary.Id, recurring.Id == Guid.Empty ? null : recurring.Id))
            {
                throw new ConflictException("This salary already has a recurring income.");
            }
        }
        else if (!amount.HasValue)
        {
            throw new ArgumentException("Amount is mandatory when the recurring income isn't linked to a salary.");
        }

        recurring.Description = description.Trim();
        recurring.Amount = amount;
        recurring.DayOfMonth = dayOfMonth;
        recurring.AccountId = accountId;
        recurring.CategoryId = categoryId;
        recurring.SalaryId = salary?.Id;
        recurring.Salary = salary;
        recurring.StartMonth = start;
        recurring.EndMonth = end;
    }

    // The category is optional, but when informed it must be the user's and of type Income
    private async Task EnsureValidCategoryAsync(Guid? categoryId, Guid userId)
    {
        if (categoryId is null)
        {
            return;
        }

        var category = await _categoryRepository.GetByIdAsync(categoryId.Value, userId)
            ?? throw new ArgumentException("Category not found.");

        if (category.Type != CategoryType.Income)
        {
            throw new ArgumentException("Category must be of type Income.");
        }
    }

    private static DateOnly FirstDay(DateOnly date) => new(date.Year, date.Month, 1);

    private DateOnly CurrentMonth()
    {
        var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
        return FirstDay(today);
    }

    private RecurringIncomeResponse MapToResponse(RecurringIncome recurring)
    {
        return new RecurringIncomeResponse(
            recurring.Id,
            recurring.Description,
            recurring.Amount,
            recurring.Amount ?? recurring.Salary?.NetAmount ?? 0,
            recurring.DayOfMonth,
            recurring.AccountId,
            recurring.CategoryId,
            recurring.SalaryId,
            recurring.Salary?.Name,
            recurring.StartMonth,
            recurring.EndMonth,
            recurring.LastGeneratedMonth,
            recurring.EndMonth == null || recurring.EndMonth >= CurrentMonth(),
            recurring.CreatedAt
        );
    }
}
