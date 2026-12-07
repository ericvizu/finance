using System.Globalization;
using Finance.DTOs.Payslip;
using Finance.Entities;
using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Features.Categories;
using Finance.Features.Incomes;
using Finance.Interfaces;
using Finance.Shared;

namespace Finance.Services;

public class PayslipService : IPayslipService
{
    public const int MaxItems = 30;

    private readonly IPayslipRepository _payslipRepository;
    private readonly ISalaryRepository _salaryRepository;
    private readonly IAccountRepository _accountRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IIncomeRepository _incomeRepository;

    public PayslipService(
        IPayslipRepository payslipRepository,
        ISalaryRepository salaryRepository,
        IAccountRepository accountRepository,
        ICategoryRepository categoryRepository,
        IIncomeRepository incomeRepository)
    {
        _payslipRepository = payslipRepository;
        _salaryRepository = salaryRepository;
        _accountRepository = accountRepository;
        _categoryRepository = categoryRepository;
        _incomeRepository = incomeRepository;
    }

    // DTO value types are nullable only so [Required] can reject missing fields;
    // the request is validated before reaching the service, so `!.Value` is safe here
    public async Task<PayslipResponse> CreateAsync(CreatePayslipRequest request, Guid userId)
    {
        var year = request.Year!.Value;
        var month = request.Month!.Value;

        // Invalid salary, account, category or lines -> ArgumentException -> 400 via GlobalExceptionHandler
        var salary = await _salaryRepository.GetByIdAsync(request.SalaryId!.Value, userId)
            ?? throw new ArgumentException("Salary not found.");
        EnsureMonthInSalaryPeriod(salary, year, month);

        if (await _payslipRepository.ExistsForMonthAsync(salary.Id, year, month))
        {
            throw new ConflictException(DuplicatedMonthMessage(year, month));
        }

        await EnsureValidAccountAsync(request.AccountId!.Value, userId);
        await EnsureValidCategoryAsync(request.CategoryId, userId);

        var items = await PrepareItemsAsync(request.Items ?? [], [], year, month, userId);
        var gross = request.GrossAmount!.Value;
        var net = ComputeNet(gross, items);

        // The net becomes the income of the month; the payslip keeps it in sync from now on
        var income = new Income
        {
            UserId = userId,
            AccountId = request.AccountId!.Value,
            CategoryId = request.CategoryId,
            Amount = net,
            Date = request.PayDate!.Value,
            Description = IncomeDescription(salary, year, month),
        };

        var payslip = new Payslip
        {
            UserId = userId,
            SalaryId = salary.Id,
            Salary = salary,
            Year = year,
            Month = month,
            PayDate = request.PayDate!.Value,
            AccountId = request.AccountId!.Value,
            CategoryId = request.CategoryId,
            GrossAmount = gross,
            NetAmount = net,
            Income = income,
            Items = items,
        };

        _payslipRepository.Add(payslip);
        await _payslipRepository.SaveChangesAsync();
        return await MapToResponseAsync(payslip);
    }

    public async Task<IReadOnlyList<PayslipResponse>> GetAllAsync(Guid userId, int? year, Guid? salaryId)
    {
        var payslips = await _payslipRepository.GetAllByUserIdAsync(userId, year, salaryId);
        var repaid = await GetRepaidAsync(payslips.SelectMany(p => p.Items));
        return payslips.Select(p => MapToResponse(p, repaid)).ToList();
    }

    public async Task<PayslipResponse?> GetByIdAsync(Guid id, Guid userId)
    {
        var payslip = await _payslipRepository.GetByIdAsync(id, userId);
        return payslip == null ? null : await MapToResponseAsync(payslip);
    }

    public async Task<PayslipResponse> UpdateByIdAsync(Guid id, UpdatePayslipRequest request, Guid userId)
    {
        var payslip = await _payslipRepository.GetByIdAsync(id, userId)
            ?? throw new NotFoundException("Payslip not found.");

        var year = request.Year!.Value;
        var month = request.Month!.Value;
        EnsureMonthInSalaryPeriod(payslip.Salary, year, month);

        if (payslip.Year != year || payslip.Month != month)
        {
            if (await _payslipRepository.ExistsForMonthAsync(payslip.SalaryId, year, month, payslip.Id))
            {
                throw new ConflictException(DuplicatedMonthMessage(year, month));
            }

            // Repayments must stay in months after their advance: moving it could break that
            if (await HasPaidBackAdvancesAsync(payslip))
            {
                throw new ConflictException(
                    "This payslip has an advance already paid back in a later payslip, so its month can't change.");
            }
        }

        if (payslip.AccountId != request.AccountId!.Value)
        {
            await EnsureValidAccountAsync(request.AccountId!.Value, userId);
        }

        if (payslip.CategoryId != request.CategoryId)
        {
            await EnsureValidCategoryAsync(request.CategoryId, userId);
        }

        // Without the list the current lines are kept, but they are validated again (the month may have changed)
        var requestItems = request.Items ?? payslip.Items.OrderBy(i => i.Id).Select(ToRequest).ToList();
        var existing = payslip.Items.ToList();
        var items = await PrepareItemsAsync(requestItems, existing, year, month, userId);

        // Lines left out of the list are removed (orphans of a required relationship are deleted)
        foreach (var removed in existing.Where(e => !items.Contains(e)))
        {
            payslip.Items.Remove(removed);
        }

        var added = items.Where(i => !existing.Contains(i)).ToList();
        _payslipRepository.AddItems(added);
        foreach (var item in added)
        {
            payslip.Items.Add(item);
        }

        var gross = request.GrossAmount!.Value;
        var net = ComputeNet(gross, items);

        payslip.Year = year;
        payslip.Month = month;
        payslip.PayDate = request.PayDate!.Value;
        payslip.AccountId = request.AccountId!.Value;
        payslip.CategoryId = request.CategoryId;
        payslip.GrossAmount = gross;
        payslip.NetAmount = net;
        payslip.UpdatedAt = DateTime.UtcNow;

        var income = await _incomeRepository.GetByIdAsync(payslip.IncomeId, userId)
            ?? throw new InvalidOperationException("The income generated by the payslip was not found.");
        income.AccountId = payslip.AccountId;
        income.CategoryId = payslip.CategoryId;
        income.Amount = net;
        income.Date = payslip.PayDate;
        income.Description = IncomeDescription(payslip.Salary, year, month);
        income.UpdatedAt = DateTime.UtcNow;

        await _payslipRepository.SaveChangesAsync();
        return await MapToResponseAsync(payslip);
    }

    // Deleting the payslip also deletes the income it generated
    public async Task<bool> DeleteByIdAsync(Guid id, Guid userId)
    {
        var payslip = await _payslipRepository.GetByIdAsync(id, userId);
        if (payslip is null)
        {
            return false;
        }

        if (await HasPaidBackAdvancesAsync(payslip))
        {
            throw new ConflictException(
                "This payslip has an advance already paid back in a later payslip; remove those repayments first.");
        }

        var income = await _incomeRepository.GetByIdAsync(payslip.IncomeId, userId);
        _payslipRepository.Remove(payslip);
        if (income is not null)
        {
            _incomeRepository.Remove(income);
        }

        return await _payslipRepository.SaveChangesAsync();
    }

    public async Task<PayslipDraftResponse> GetDraftAsync(Guid salaryId, int year, int month, Guid userId)
    {
        var salary = await _salaryRepository.GetByIdAsync(salaryId, userId)
            ?? throw new NotFoundException("Salary not found.");
        EnsureMonthInSalaryPeriod(salary, year, month);

        if (await _payslipRepository.ExistsForMonthAsync(salary.Id, year, month))
        {
            throw new ConflictException(DuplicatedMonthMessage(year, month));
        }

        var previous = await _payslipRepository.GetPreviousAsync(salary.Id, year, month, userId);

        // Deductions usually repeat (INSS, VT + VR, health plan); earnings like overtime or 1/3 of vacation don't
        var items = new List<PayslipDraftItemResponse>();
        if (previous is not null)
        {
            items.AddRange(previous.Items
                .Where(i => i.Type == PayslipItemType.Deduction)
                .OrderBy(i => i.Id)
                .Select(i => new PayslipDraftItemResponse(i.Type, i.Description, i.Amount, null, null)));
        }

        // Next installment of each open advance: what is left split by the installments still to come
        foreach (var advance in await _payslipRepository.GetOpenAdvancesAsync(userId, year, month))
        {
            var remaining = advance.Amount - advance.Repayments.Sum(r => r.Amount);
            var count = advance.InstallmentCount ?? 1;
            var number = advance.Repayments.Count + 1;
            var installmentsLeft = Math.Max(count - advance.Repayments.Count, 1);
            var amount = installmentsLeft == 1
                ? remaining
                : Math.Round(remaining / installmentsLeft, 2, MidpointRounding.AwayFromZero);

            var description = $"{advance.Description} – desconto {Math.Min(number, count)}/{count}";
            if (description.Length > 100)
            {
                description = description[..100];
            }

            items.Add(new PayslipDraftItemResponse(
                PayslipItemType.AdvanceRepayment, description, amount, null, advance.Id));
        }

        var gross = salary.GrossAmount;
        var net = gross
            + items.Where(i => IsEarning(i.Type)).Sum(i => i.Amount)
            - items.Where(i => !IsEarning(i.Type)).Sum(i => i.Amount);

        return new PayslipDraftResponse(
            salary.Id,
            year,
            month,
            SuggestPayDate(previous, year, month),
            previous?.AccountId,
            previous?.CategoryId,
            gross,
            net,
            items);
    }

    // Validates the lines and turns them into entities. On update, `existing` are the current lines:
    // a request line with the Id of one of them updates it in place (the same instance is returned)
    private async Task<List<PayslipItem>> PrepareItemsAsync(
        IReadOnlyList<PayslipItemRequest> requests, IReadOnlyList<PayslipItem> existing,
        int year, int month, Guid userId)
    {
        if (requests.Count > MaxItems)
        {
            throw new ArgumentException($"A payslip can have at most {MaxItems} items.");
        }

        var keptIds = requests.Where(r => r.Id.HasValue).Select(r => r.Id!.Value).ToList();
        if (keptIds.Count != keptIds.Distinct().Count())
        {
            throw new ArgumentException("The same item was sent more than once.");
        }

        foreach (var request in requests)
        {
            EnsureTypeFields(request);
            if (request.Id.HasValue && existing.All(e => e.Id != request.Id.Value))
            {
                throw new ArgumentException("Item not found in this payslip.");
            }
        }

        await EnsureAdvancesKeepTheirRepaymentsAsync(requests, existing);
        await EnsureValidRepaymentsAsync(requests, existing, year, month, userId);

        // New lines get ids here, sorted, so ordering by id keeps the order they were sent (see ExpenseService)
        var newIds = requests.Where(r => !r.Id.HasValue).Select(_ => Guid.CreateVersion7()).Order().ToList();
        var next = 0;

        var items = new List<PayslipItem>();
        foreach (var request in requests)
        {
            var item = request.Id.HasValue
                ? existing.First(e => e.Id == request.Id.Value)
                : new PayslipItem { Id = newIds[next++] };

            item.Type = request.Type!.Value;
            item.Description = request.Description.Trim();
            item.Amount = request.Amount!.Value;
            item.InstallmentCount = request.InstallmentCount;
            item.AdvanceId = request.AdvanceId;
            items.Add(item);
        }

        return items;
    }

    // Advance lines have an installment count; repayment lines point to their advance; the others have neither
    private static void EnsureTypeFields(PayslipItemRequest request)
    {
        var type = request.Type!.Value;

        if (type == PayslipItemType.Advance && request.InstallmentCount is null)
        {
            throw new ArgumentException("An advance needs the number of months it will be paid back in.");
        }

        if (type != PayslipItemType.Advance && request.InstallmentCount is not null)
        {
            throw new ArgumentException("Only advances have an installment count.");
        }

        if (type == PayslipItemType.AdvanceRepayment && request.AdvanceId is null)
        {
            throw new ArgumentException("An advance repayment needs the advance it pays back.");
        }

        if (type != PayslipItemType.AdvanceRepayment && request.AdvanceId is not null)
        {
            throw new ArgumentException("Only advance repayments point to an advance.");
        }
    }

    // An advance already (partly) paid back in later payslips can't be removed, change type or go below
    // what was paid back
    private async Task EnsureAdvancesKeepTheirRepaymentsAsync(
        IReadOnlyList<PayslipItemRequest> requests, IReadOnlyList<PayslipItem> existing)
    {
        var advanceIds = existing.Where(e => e.Type == PayslipItemType.Advance).Select(e => e.Id).ToList();
        var repaid = await _payslipRepository.GetRepaidAmountsAsync(advanceIds);

        foreach (var (advanceId, total) in repaid)
        {
            var advance = existing.First(e => e.Id == advanceId);
            var request = requests.FirstOrDefault(r => r.Id == advanceId);

            if (request is null || request.Type != PayslipItemType.Advance)
            {
                throw new ConflictException(
                    $"The advance '{advance.Description}' was already paid back in a later payslip and can't be removed.");
            }

            if (request.Amount!.Value < total)
            {
                throw new ArgumentException(string.Format(CultureInfo.InvariantCulture,
                    "The advance '{0}' can't be lower than what was already paid back ({1:0.00}).",
                    advance.Description, total));
            }
        }
    }

    // A repayment pays back an advance of the user from an earlier month, and the repayments of an advance
    // (in all payslips) can't add up to more than the advance
    private async Task EnsureValidRepaymentsAsync(
        IReadOnlyList<PayslipItemRequest> requests, IReadOnlyList<PayslipItem> existing,
        int year, int month, Guid userId)
    {
        var byAdvance = requests
            .Where(r => r.Type == PayslipItemType.AdvanceRepayment)
            .GroupBy(r => r.AdvanceId!.Value)
            .ToList();
        if (byAdvance.Count == 0)
        {
            return;
        }

        // The repayments of this payslip are all replaced by the request, so they don't count as paid back
        var repaidElsewhere = await _payslipRepository.GetRepaidAmountsAsync(
            byAdvance.Select(g => g.Key).ToList(), existing.Select(e => e.Id).ToList());

        foreach (var group in byAdvance)
        {
            var advance = await _payslipRepository.GetItemByIdAsync(group.Key, userId);
            if (advance is null || advance.Type != PayslipItemType.Advance)
            {
                throw new ArgumentException("Advance not found.");
            }

            if (advance.Payslip.Year * 12 + advance.Payslip.Month >= year * 12 + month)
            {
                throw new ArgumentException("An advance can only be paid back in a later month.");
            }

            var remaining = advance.Amount - repaidElsewhere.GetValueOrDefault(group.Key);
            var total = group.Sum(r => r.Amount!.Value);
            if (total > remaining)
            {
                throw new ArgumentException(string.Format(CultureInfo.InvariantCulture,
                    "Repayments of '{0}' exceed what is left of the advance ({1:0.00}).",
                    advance.Description, remaining));
            }
        }
    }

    private async Task<bool> HasPaidBackAdvancesAsync(Payslip payslip)
    {
        var advanceIds = payslip.Items.Where(i => i.Type == PayslipItemType.Advance).Select(i => i.Id).ToList();
        return await _payslipRepository.HasRepaymentsAsync(advanceIds);
    }

    private static decimal ComputeNet(decimal gross, IReadOnlyList<PayslipItem> items)
    {
        var net = gross + TotalEarnings(items) - TotalDeductions(items);
        if (net <= 0)
        {
            throw new ArgumentException(string.Format(CultureInfo.InvariantCulture,
                "The net must be greater than zero; with these items it would be {0:0.00}.", net));
        }

        return net;
    }

    private static bool IsEarning(PayslipItemType type) =>
        type is PayslipItemType.Earning or PayslipItemType.Advance;

    private static decimal TotalEarnings(IEnumerable<PayslipItem> items) =>
        items.Where(i => IsEarning(i.Type)).Sum(i => i.Amount);

    private static decimal TotalDeductions(IEnumerable<PayslipItem> items) =>
        items.Where(i => !IsEarning(i.Type)).Sum(i => i.Amount);

    // The payslip month must overlap the salary period (start date to end date, or still active)
    private static void EnsureMonthInSalaryPeriod(Salary salary, int year, int month)
    {
        var first = new DateOnly(year, month, 1);
        var last = first.AddMonths(1).AddDays(-1);
        if (salary.StartDate > last || salary.EndDate < first)
        {
            throw new ArgumentException("The payslip month must be within the salary period.");
        }
    }

    // Same distance from the reference month as the previous payslip (e.g. paid on the 5th of the next month);
    // without one, the last day of the month
    private static DateOnly SuggestPayDate(Payslip? previous, int year, int month)
    {
        var reference = new DateOnly(year, month, 1);
        if (previous is null)
        {
            return reference.AddMonths(1).AddDays(-1);
        }

        var offset = (previous.PayDate.Year * 12 + previous.PayDate.Month) - (previous.Year * 12 + previous.Month);
        var target = reference.AddMonths(offset);
        var day = Math.Min(previous.PayDate.Day, DateTime.DaysInMonth(target.Year, target.Month));
        return new DateOnly(target.Year, target.Month, day);
    }

    private async Task EnsureValidAccountAsync(Guid accountId, Guid userId)
    {
        var account = await _accountRepository.GetByIdAsync(accountId, userId)
            ?? throw new ArgumentException("Account not found.");

        // An income in a Person account means "you paid for her", not a salary
        if (account.Type == AccountType.Person)
        {
            throw new ArgumentException("The net can't be received in a Person account.");
        }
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

    private static string DuplicatedMonthMessage(int year, int month) =>
        $"There is already a payslip of this salary for {month:D2}/{year}.";

    private static string IncomeDescription(Salary salary, int year, int month) =>
        $"{salary.Name} {month:D2}/{year}";

    private static PayslipItemRequest ToRequest(PayslipItem item) =>
        new(item.Type, item.Description, item.Amount, item.InstallmentCount, item.AdvanceId, item.Id);

    private async Task<IReadOnlyDictionary<Guid, decimal>> GetRepaidAsync(IEnumerable<PayslipItem> items)
    {
        var advanceIds = items.Where(i => i.Type == PayslipItemType.Advance).Select(i => i.Id).ToList();
        return await _payslipRepository.GetRepaidAmountsAsync(advanceIds);
    }

    private async Task<PayslipResponse> MapToResponseAsync(Payslip payslip)
    {
        var repaid = await GetRepaidAsync(payslip.Items);
        return MapToResponse(payslip, repaid);
    }

    private static PayslipResponse MapToResponse(Payslip payslip, IReadOnlyDictionary<Guid, decimal> repaid)
    {
        return new PayslipResponse(
            payslip.Id,
            payslip.SalaryId,
            payslip.Salary.Name,
            payslip.Year,
            payslip.Month,
            payslip.PayDate,
            payslip.AccountId,
            payslip.CategoryId,
            payslip.GrossAmount,
            TotalEarnings(payslip.Items),
            TotalDeductions(payslip.Items),
            payslip.NetAmount,
            payslip.IncomeId,
            payslip.CreatedAt,
            payslip.Items
                .OrderBy(i => i.Id)
                .Select(i =>
                {
                    decimal? paid = i.Type == PayslipItemType.Advance ? repaid.GetValueOrDefault(i.Id) : null;
                    return new PayslipItemResponse(
                        i.Id, i.Type, i.Description, i.Amount, i.InstallmentCount, i.AdvanceId,
                        paid, paid is null ? null : i.Amount - paid);
                })
                .ToList()
        );
    }
}
