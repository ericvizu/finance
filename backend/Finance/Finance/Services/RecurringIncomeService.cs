using Finance.DTOs.Payslip;
using Finance.DTOs.RecurringIncome;
using Finance.Entities;
using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Features.Categories;
using Finance.Features.Incomes;
using Finance.Interfaces;
using Finance.Shared;

namespace Finance.Services;

public class RecurringIncomeService : IRecurringIncomeService
{
    private readonly IRecurringIncomeRepository _repository;
    private readonly IAccountRepository _accountRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly ISalaryRepository _salaryRepository;
    private readonly IIncomeRepository _incomeRepository;
    private readonly IPayslipRepository _payslipRepository;
    private readonly IPayslipService _payslipService;
    private readonly TimeProvider _timeProvider;

    private const string FirstPayslipDeduction = "Descontos";

    public RecurringIncomeService(
        IRecurringIncomeRepository repository,
        IAccountRepository accountRepository,
        ICategoryRepository categoryRepository,
        ISalaryRepository salaryRepository,
        IIncomeRepository incomeRepository,
        IPayslipRepository payslipRepository,
        IPayslipService payslipService,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _accountRepository = accountRepository;
        _categoryRepository = categoryRepository;
        _salaryRepository = salaryRepository;
        _incomeRepository = incomeRepository;
        _payslipRepository = payslipRepository;
        _payslipService = payslipService;
        _timeProvider = timeProvider;
    }

    // Generates every month still missing up to the current one: a plain recurring income becomes an income
    // on its day; one linked to a salary becomes that month's payslip (from the payslip draft), whose net is
    // the income. Each month is generated once (LastGeneratedMonth), so calling it again creates nothing.
    // It all runs in one transaction under a per-user lock, so two tabs opening at once don't generate twice
    public async Task<GenerateRecurringIncomesResponse> GenerateAsync(Guid userId)
    {
        await using var transaction = await _repository.BeginGenerationAsync(userId);

        var current = CurrentMonth();
        // Built after saving: a new income only has its id then
        var generated = new List<Func<GeneratedRecurringIncomeResponse>>();

        foreach (var recurring in await _repository.GetPendingAsync(userId, current))
        {
            var from = recurring.LastGeneratedMonth?.AddMonths(1) ?? recurring.StartMonth;
            var to = recurring.EndMonth is { } end && end < current ? end : current;

            for (var month = from; month <= to; month = month.AddMonths(1))
            {
                if (recurring.SalaryId.HasValue)
                {
                    var item = await GeneratePayslipAsync(recurring, month, userId);
                    if (item is not null)
                    {
                        generated.Add(() => item);
                    }
                }
                else
                {
                    generated.Add(GenerateIncome(recurring, month, userId));
                }
            }

            if (from <= to)
            {
                recurring.LastGeneratedMonth = to;
            }
        }

        await _repository.SaveChangesAsync();
        await transaction.CommitAsync();

        var items = generated.Select(build => build()).ToList();
        return new GenerateRecurringIncomesResponse(
            items.Count(i => i.PayslipId is null),
            items.Count(i => i.PayslipId is not null),
            items);
    }

    private Func<GeneratedRecurringIncomeResponse> GenerateIncome(RecurringIncome recurring, DateOnly month, Guid userId)
    {
        var income = new Income
        {
            UserId = userId,
            AccountId = recurring.AccountId,
            CategoryId = recurring.CategoryId,
            Amount = recurring.Amount!.Value,
            Date = DayIn(month, recurring.DayOfMonth),
            Description = recurring.Description,
            RecurringIncomeId = recurring.Id,
        };
        _incomeRepository.Add(income);

        return () => new GeneratedRecurringIncomeResponse(
            recurring.Id, recurring.Description, month.Year, month.Month, income.Id, null, income.Amount);
    }

    // The payslip of the month from its draft (deductions of the previous payslip, open advances), received
    // in the recurring income's account and category. Months outside the salary period, or that already have
    // a payslip (typed by hand), are skipped
    private async Task<GeneratedRecurringIncomeResponse?> GeneratePayslipAsync(
        RecurringIncome recurring, DateOnly month, Guid userId)
    {
        var salary = recurring.Salary!;
        var last = month.AddMonths(1).AddDays(-1);
        if (salary.StartDate > last || salary.EndDate < month)
        {
            return null;
        }

        if (await _payslipRepository.ExistsForMonthAsync(salary.Id, month.Year, month.Month))
        {
            return null;
        }

        PayslipDraftResponse draft;
        try
        {
            draft = await _payslipService.GetDraftAsync(salary.Id, month.Year, month.Month, userId);
        }
        catch (Exception e) when (e is ArgumentException or ConflictException)
        {
            return null;
        }

        // Paid on the recurring income's day, in the same month as the previous payslip was paid relative to
        // its own (e.g. the 5th of the following month); the first one in the month itself
        var draftReference = new DateOnly(month.Year, month.Month, 1);
        var offset = (draft.PayDate.Year * 12 + draft.PayDate.Month) - (draftReference.Year * 12 + draftReference.Month);
        var payDate = draft.AccountId is null
            ? DayIn(month, recurring.DayOfMonth)
            : DayIn(month.AddMonths(offset), recurring.DayOfMonth);

        var items = draft.Items
            .Select(i => new PayslipItemRequest(i.Type, i.Description, i.Amount, i.InstallmentCount, i.AdvanceId))
            .ToList();

        // No previous payslip to copy deductions from: the difference between the salary's gross and net, in one
        // line, so the net is the salary's (the user details the lines in the payslip when they want)
        if (draft.AccountId is null && salary.GrossAmount > salary.NetAmount)
        {
            items.Add(new PayslipItemRequest(
                PayslipItemType.Deduction, FirstPayslipDeduction, salary.GrossAmount - salary.NetAmount));
        }

        var request = new CreatePayslipRequest(
            salary.Id, month.Year, month.Month, payDate, recurring.AccountId, draft.GrossAmount, recurring.CategoryId, items);

        try
        {
            var payslip = await _payslipService.CreateAsync(request, userId);
            return new GeneratedRecurringIncomeResponse(
                recurring.Id, recurring.Description, month.Year, month.Month,
                payslip.IncomeId, payslip.Id, payslip.NetAmount);
        }
        catch (Exception e) when (e is ArgumentException or ConflictException)
        {
            // A draft that doesn't make a valid payslip (e.g. deductions above the gross) is left for the user
            return null;
        }
    }

    // Day of the month, or its last day when the month is shorter (31 -> 28 in February)
    private static DateOnly DayIn(DateOnly month, int day) =>
        new(month.Year, month.Month, Math.Min(day, DateTime.DaysInMonth(month.Year, month.Month)));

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

    // The month in Brasília time, not the server's (UTC in Docker): at 21h of the last day it's still that month
    private DateOnly CurrentMonth()
    {
        var now = TimeZoneInfo.ConvertTime(_timeProvider.GetUtcNow(), BrasiliaTime);
        return new DateOnly(now.Year, now.Month, 1);
    }

    private static readonly TimeZoneInfo BrasiliaTime = FindBrasiliaTime();

    // Without the time zone database, UTC-3 (Brazil has no daylight saving time since 2019)
    private static TimeZoneInfo FindBrasiliaTime()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.CreateCustomTimeZone("Brasilia", TimeSpan.FromHours(-3), "Brasilia", "Brasilia");
        }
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
