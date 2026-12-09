using Finance.Entities;
using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Features.Categories;
using Finance.Features.RecurringIncomes;
using Finance.Shared;

namespace Finance.Features.Salaries;

// A salary with how its net is received (account and pay day): it keeps a recurring income linked to it, which
// generates each month's payslip and its income on the pay day (RecurringIncomeService.GenerateAsync). So the
// month's "Entrou" gets the net without registering a separate fixed income
public class SalaryService : ISalaryService
{
    private readonly ISalaryRepository _repository;
    private readonly IRecurringIncomeRepository _recurringIncomeRepository;
    private readonly IAccountRepository _accountRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly TimeProvider _timeProvider;

    public SalaryService(
        ISalaryRepository repository,
        IRecurringIncomeRepository recurringIncomeRepository,
        IAccountRepository accountRepository,
        ICategoryRepository categoryRepository,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _recurringIncomeRepository = recurringIncomeRepository;
        _accountRepository = accountRepository;
        _categoryRepository = categoryRepository;
        _timeProvider = timeProvider;
    }

    // DTO value types are nullable only so [Required] can reject missing fields;
    // the request is validated before reaching the service, so `!.Value` is safe here
    public async Task<SalaryResponse?> CreateAsync(CreateSalaryRequest request, Guid userId)
    {
        ValidateDates(request.StartDate!.Value, request.EndDate);
        await ValidatePaymentAsync(request.AccountId, request.PayDay, request.CategoryId, userId);

        var salary = new Salary
        {
            UserId = userId,
            Name = request.Name,
            GrossAmount = request.GrossAmount!.Value,
            NetAmount = request.NetAmount!.Value,
            StartDate = request.StartDate!.Value,
            EndDate = request.EndDate
        };

        _repository.Add(salary);
        await _repository.SaveChangesAsync();
        var recurring = await SyncRecurringIncomeAsync(salary, request.AccountId, request.PayDay, request.CategoryId, userId);
        return MapToResponse(salary, recurring);
    }

    public async Task<IEnumerable<SalaryResponse>> GetAllByUserIdAsync(Guid userId)
    {
        var salaries = await _repository.GetAllByUserIdAsync(userId);
        var recurring = await RecurringBySalaryAsync(userId);
        return salaries.Select(s => MapToResponse(s, recurring.GetValueOrDefault(s.Id)));
    }

    public async Task<IEnumerable<SalaryResponse>> GetActiveByUserIdAsync(Guid userId)
    {
        var salaries = await _repository.GetActiveByUserIdAsync(userId);
        var recurring = await RecurringBySalaryAsync(userId);
        return salaries.Select(s => MapToResponse(s, recurring.GetValueOrDefault(s.Id)));
    }

    public async Task<SalaryResponse?> GetByIdAsync(Guid id, Guid userId)
    {
        var salary = await _repository.GetByIdAsync(id, userId);
        return salary is null ? null : MapToResponse(salary, await _recurringIncomeRepository.GetBySalaryIdAsync(id));
    }

    public async Task<SalaryResponse?> UpdateByIdAsync(Guid id, UpdateSalaryRequest request, Guid userId)
    {
        ValidateDates(request.StartDate!.Value, request.EndDate);

        var salary = await _repository.GetByIdAsync(id, userId);
        if (salary is null) return null;
        await ValidatePaymentAsync(request.AccountId, request.PayDay, request.CategoryId, userId);

        salary.Name = request.Name;
        salary.GrossAmount = request.GrossAmount!.Value;
        salary.NetAmount = request.NetAmount!.Value;
        salary.StartDate = request.StartDate!.Value;
        salary.EndDate = request.EndDate;

        salary.UpdatedAt = DateTime.UtcNow;

        await _repository.SaveChangesAsync();
        var recurring = await SyncRecurringIncomeAsync(salary, request.AccountId, request.PayDay, request.CategoryId, userId);
        return MapToResponse(salary, recurring);
    }

    public async Task<bool> DeleteByIdAsync(Guid id, Guid userId)
    {
        var salary = await _repository.GetByIdAsync(id, userId);
        if (salary is null) return false;

        // The payslips (and the incomes they generated) are the history of the salary
        if (await _repository.HasPayslipsAsync(id))
            throw new ConflictException("This salary has payslips and can't be deleted; set an end date instead.");

        // Without payslips nothing was generated: its recurring income goes with it
        if (await _recurringIncomeRepository.GetBySalaryIdAsync(id) is { } recurring)
        {
            _recurringIncomeRepository.Remove(recurring);
            await _recurringIncomeRepository.SaveChangesAsync();
        }

        _repository.Remove(salary);
        return await _repository.SaveChangesAsync();
    }

    // Auxiliary methods

    // Account and pay day go together; the account must be the user's and not a person (the net is yours), the
    // category the user's and of type Income. Invalid -> ArgumentException -> 400, before anything is saved
    private async Task ValidatePaymentAsync(Guid? accountId, int? payDay, Guid? categoryId, Guid userId)
    {
        if (accountId.HasValue != payDay.HasValue)
            throw new ArgumentException("Account and pay day must be informed together.");
        if (accountId is null)
        {
            if (categoryId.HasValue)
                throw new ArgumentException("Category needs the account and pay day.");
            return;
        }

        var account = await _accountRepository.GetByIdAsync(accountId.Value, userId)
            ?? throw new ArgumentException("Account not found.");
        if (account.Type == AccountType.Person)
            throw new ArgumentException("The net can't be received in a Person account.");

        if (categoryId.HasValue)
        {
            var category = await _categoryRepository.GetByIdAsync(categoryId.Value, userId)
                ?? throw new ArgumentException("Category not found.");
            if (category.Type != CategoryType.Income)
                throw new ArgumentException("Category must be of type Income.");
        }
    }

    // Keeps the salary's recurring income in step: its months follow the salary's dates and, when the account and
    // pay day are informed, it is created or gets them. A new one starts in the current month (or later, with the
    // salary), so past months don't get payslips all at once. Without account and pay day an existing one stays
    // as it is (only its months and name follow the salary)
    private async Task<RecurringIncome?> SyncRecurringIncomeAsync(
        Salary salary, Guid? accountId, int? payDay, Guid? categoryId, Guid userId)
    {
        var recurring = await _recurringIncomeRepository.GetBySalaryIdAsync(salary.Id);
        if (recurring is null && accountId is null)
        {
            return null;
        }

        var salaryStart = FirstDay(salary.StartDate);
        if (recurring is null)
        {
            var currentMonth = FirstDay(BrasiliaClock.Today(_timeProvider));
            recurring = new RecurringIncome
            {
                UserId = userId,
                SalaryId = salary.Id,
                StartMonth = salaryStart > currentMonth ? salaryStart : currentMonth,
            };
            _recurringIncomeRepository.Add(recurring);
        }
        else
        {
            // Only forward: moving the start back would generate past months all at once
            recurring.StartMonth = Max(salaryStart, recurring.StartMonth);
            recurring.UpdatedAt = DateTime.UtcNow;
        }

        recurring.Description = salary.Name;
        recurring.Amount = null;
        recurring.EndMonth = salary.EndDate.HasValue ? FirstDay(salary.EndDate.Value) : null;
        if (recurring.EndMonth < recurring.StartMonth)
        {
            recurring.EndMonth = recurring.StartMonth;
        }
        if (accountId.HasValue)
        {
            recurring.AccountId = accountId.Value;
            recurring.DayOfMonth = payDay!.Value;
            recurring.CategoryId = categoryId;
        }

        await _recurringIncomeRepository.SaveChangesAsync();
        return recurring;
    }

    private async Task<Dictionary<Guid, RecurringIncome>> RecurringBySalaryAsync(Guid userId)
    {
        return (await _recurringIncomeRepository.GetAllByUserIdAsync(userId))
            .Where(r => r.SalaryId.HasValue)
            .GroupBy(r => r.SalaryId!.Value)
            .ToDictionary(g => g.Key, g => g.First());
    }

    private static DateOnly FirstDay(DateOnly date) => new(date.Year, date.Month, 1);

    private static DateOnly Max(DateOnly a, DateOnly b) => a > b ? a : b;

    private static SalaryResponse MapToResponse(Salary salary, RecurringIncome? recurring)
    {
        return new SalaryResponse(
            salary.Id,
            salary.Name,
            salary.GrossAmount,
            salary.NetAmount,
            salary.StartDate,
            salary.EndDate,
            recurring?.AccountId,
            recurring?.DayOfMonth,
            recurring?.CategoryId
        );
    }

    private static void ValidateDates(DateOnly startDate, DateOnly? endDate)
    {
        if (endDate < startDate)
            throw new ArgumentException("End date cannot be earlier than start date.");
    }
}
