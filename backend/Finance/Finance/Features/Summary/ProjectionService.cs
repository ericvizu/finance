using Finance.Entities;
using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Features.CreditCards;
using Finance.Features.Invoices;
using Finance.Features.Payslips;
using Finance.Features.RecurringExpenses;
using Finance.Features.RecurringIncomes;
using Finance.Features.Salaries;
using Finance.Shared;

namespace Finance.Features.Summary;

// Projection of the next months (the future tabs of the spreadsheet): what is already registered in each month plus
// what the fixed incomes, fixed expenses and salaries will add when their month comes. Nothing is saved. A fixed
// expense on a card counts in the invoice month of its date (Netflix on day 29 on Picpay is next month's invoice)
public class ProjectionService : IProjectionService
{
    private readonly ISummaryService _summaryService;
    private readonly IRecurringIncomeRepository _recurringIncomeRepository;
    private readonly IRecurringExpenseRepository _recurringExpenseRepository;
    private readonly ISalaryRepository _salaryRepository;
    private readonly IPayslipRepository _payslipRepository;
    private readonly IAccountRepository _accountRepository;
    private readonly IInvoicePeriodService _invoicePeriodService;
    private readonly TimeProvider _timeProvider;

    public ProjectionService(
        ISummaryService summaryService,
        IRecurringIncomeRepository recurringIncomeRepository,
        IRecurringExpenseRepository recurringExpenseRepository,
        ISalaryRepository salaryRepository,
        IPayslipRepository payslipRepository,
        IAccountRepository accountRepository,
        IInvoicePeriodService invoicePeriodService,
        TimeProvider timeProvider)
    {
        _summaryService = summaryService;
        _recurringIncomeRepository = recurringIncomeRepository;
        _recurringExpenseRepository = recurringExpenseRepository;
        _salaryRepository = salaryRepository;
        _payslipRepository = payslipRepository;
        _accountRepository = accountRepository;
        _invoicePeriodService = invoicePeriodService;
        _timeProvider = timeProvider;
    }

    public async Task<ProjectionResponse> GetAsync(Guid userId, int months)
    {
        if (months is < 1 or > 24)
        {
            throw new ArgumentException("Months must be between 1 and 24.");
        }

        var today = BrasiliaClock.Today(_timeProvider);
        var first = new DateOnly(today.Year, today.Month, 1).AddMonths(1);

        var people = (await _accountRepository.GetAllByUserIdAsync(userId, AccountType.Person))
            .Select(a => a.Id).ToHashSet();
        var incomes = await _recurringIncomeRepository.GetAllByUserIdAsync(userId);
        var expenses = await _recurringExpenseRepository.GetAllByUserIdAsync(userId);
        var salaries = await SalaryPlansAsync(userId, incomes, first);
        var recurringExpenses = RecurringExpensesByMonth(
            expenses, await _invoicePeriodService.GetCalendarAsync(userId), first, months);
        // Open advances are paid back once a month, from the first salary paid (like the payslip draft)
        var advances = (await _payslipRepository.GetOpenAdvancesAsync(userId, first.Year, first.Month))
            .Select(a => new AdvancePlan(a.Amount - a.Repayments.Sum(r => r.Amount),
                Math.Max((a.InstallmentCount ?? 1) - a.Repayments.Count, 1)))
            .ToList();

        var result = new List<ProjectionMonthResponse>();
        var accumulated = 0m;
        for (var i = 0; i < months; i++)
        {
            var month = first.AddMonths(i);
            var registered = await _summaryService.GetMonthlyAsync(userId, month.Year, month.Month);

            // A fixed income in a person account is her paying you back: it deducts from the expenses
            var recurringIncome = 0m;
            var recurringExpense = recurringExpenses[i];
            foreach (var fixedIncome in incomes.Where(r => r.SalaryId is null && r.Amount is not null
                && IsPending(r.StartMonth, r.EndMonth, r.LastGeneratedMonth, month)))
            {
                if (people.Contains(fixedIncome.AccountId))
                {
                    recurringExpense -= fixedIncome.Amount!.Value;
                }
                else
                {
                    recurringIncome += fixedIncome.Amount!.Value;
                }
            }

            var salary = 0m;
            var advancesPaid = false;
            foreach (var plan in salaries.Where(s => s.IsDue(month)))
            {
                if (await _payslipRepository.ExistsForMonthAsync(plan.SalaryId, month.Year, month.Month))
                {
                    continue; // already registered: its income is in the month
                }

                salary += plan.Net - (advancesPaid ? 0 : PayAdvances(advances));
                advancesPaid = true;
            }

            var income = registered.TotalIncome + recurringIncome + salary;
            var expense = registered.TotalExpense + recurringExpense;
            accumulated += income - expense;
            result.Add(new ProjectionMonthResponse(
                month.Year, month.Month, income, expense, income - expense, accumulated,
                registered.TotalIncome, registered.TotalExpense, recurringIncome, recurringExpense, salary));
        }

        return new ProjectionResponse(result, accumulated);
    }

    // The fixed expenses still to generate, added up by the month they count in: the calendar month of the
    // occurrence or, on a card, the invoice month of its date. From this month's occurrence on, since one dated at
    // the end of this month may already be in next month's invoice
    private static decimal[] RecurringExpensesByMonth(
        IReadOnlyList<RecurringExpense> expenses, InvoiceCalendar calendar, DateOnly first, int months)
    {
        var totals = new decimal[months];
        foreach (var expense in expenses)
        {
            for (var occurrence = first.AddMonths(-1); occurrence < first.AddMonths(months); occurrence = occurrence.AddMonths(1))
            {
                if (!IsPending(expense.StartMonth, expense.EndMonth, expense.LastGeneratedMonth, occurrence))
                {
                    continue;
                }

                var date = InvoiceDates.DayInMonth(occurrence.Year, occurrence.Month, Math.Clamp(expense.DayOfMonth, 1, 31));
                var month = calendar.InvoiceMonthOf(expense.AccountId, date) ?? occurrence;
                var index = (month.Year - first.Year) * 12 + month.Month - first.Month;
                if (index >= 0 && index < months)
                {
                    totals[index] += expense.Amount;
                }
            }
        }
        return totals;
    }

    // Generated up to the month before it, inside its period
    private static bool IsPending(DateOnly start, DateOnly? end, DateOnly? lastGenerated, DateOnly month) =>
        start <= month && (end is null || month <= end) && (lastGenerated is null || lastGenerated < month);

    // The salaries behind fixed incomes: the net of the last payslip's gross and deductions (earnings like overtime or
    // 1/3 of vacation don't repeat), or the salary's own net before the first payslip
    private async Task<List<SalaryPlan>> SalaryPlansAsync(Guid userId, IReadOnlyList<RecurringIncome> incomes, DateOnly first)
    {
        var plans = new List<SalaryPlan>();
        foreach (var income in incomes.Where(r => r.SalaryId is not null))
        {
            var salary = await _salaryRepository.GetByIdAsync(income.SalaryId!.Value, userId);
            if (salary is null)
            {
                continue;
            }

            var previous = await _payslipRepository.GetPreviousAsync(salary.Id, first.Year, first.Month, userId);
            var net = previous is null
                ? salary.NetAmount
                : salary.GrossAmount - previous.Items.Where(i => i.Type == PayslipItemType.Deduction).Sum(i => i.Amount);
            plans.Add(new SalaryPlan(salary.Id, net, income.StartMonth, income.EndMonth, income.LastGeneratedMonth,
                salary.StartDate, salary.EndDate));
        }
        return plans;
    }

    // The installment of each open advance that falls in the month: what is left split by the installments to come
    private static decimal PayAdvances(List<AdvancePlan> advances)
    {
        var total = 0m;
        foreach (var advance in advances.Where(a => a.Remaining > 0))
        {
            var amount = advance.InstallmentsLeft <= 1
                ? advance.Remaining
                : Math.Round(advance.Remaining / advance.InstallmentsLeft, 2, MidpointRounding.AwayFromZero);
            advance.Remaining -= amount;
            advance.InstallmentsLeft--;
            total += amount;
        }
        return total;
    }

    private sealed class AdvancePlan(decimal remaining, int installmentsLeft)
    {
        public decimal Remaining { get; set; } = remaining;
        public int InstallmentsLeft { get; set; } = installmentsLeft;
    }

    private sealed record SalaryPlan(
        Guid SalaryId, decimal Net, DateOnly StartMonth, DateOnly? EndMonth, DateOnly? LastGenerated,
        DateOnly SalaryStart, DateOnly? SalaryEnd)
    {
        // The fixed income is pending in the month and the salary is still on
        public bool IsDue(DateOnly month) =>
            IsPending(StartMonth, EndMonth, LastGenerated, month)
            && new DateOnly(SalaryStart.Year, SalaryStart.Month, 1) <= month
            && (SalaryEnd is null || month <= SalaryEnd.Value);
    }
}
