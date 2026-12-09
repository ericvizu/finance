using Finance.Entities;
using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Features.Categories;
using Finance.Features.Expenses;
using Finance.Features.Incomes;
using Finance.Features.Invoices;

namespace Finance.Features.Summary;

// Summaries for the Month and Year screens: totals of the month by account and by category, what is settled
// with each person, and the year month by month. A "month" is the calendar month for most accounts and, for
// each card with due day and closing, its invoice of the month (see InvoiceMonths): Picpay in December is the
// invoice from 26/11 to 28/12, the way the spreadsheet counts it
public class SummaryService : ISummaryService
{
    private readonly IExpenseRepository _expenseRepository;
    private readonly IIncomeRepository _incomeRepository;
    private readonly IAccountRepository _accountRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IInvoicePeriodService _invoicePeriodService;

    public SummaryService(
        IExpenseRepository expenseRepository,
        IIncomeRepository incomeRepository,
        IAccountRepository accountRepository,
        ICategoryRepository categoryRepository,
        IInvoicePeriodService invoicePeriodService)
    {
        _expenseRepository = expenseRepository;
        _incomeRepository = incomeRepository;
        _accountRepository = accountRepository;
        _categoryRepository = categoryRepository;
        _invoicePeriodService = invoicePeriodService;
    }

    public async Task<MonthlySummaryResponse> GetMonthlyAsync(Guid userId, int year, int month)
    {
        MonthBounds(year, month);
        var scope = (await _invoicePeriodService.GetCalendarAsync(userId)).Month(year, month);

        var expenses = await ExpensesAsync(userId, scope);
        var incomes = await _incomeRepository.GetTotalsAsync(userId, scope);
        var accounts = (await _accountRepository.GetAllByUserIdAsync(userId)).ToDictionary(a => a.Id);
        var categories = (await _categoryRepository.GetAllByUserIdAsync(userId)).ToDictionary(c => c.Id);

        var (totalIncome, totalExpense, peopleDeduction) = Totals(expenses, incomes, accounts);
        var realIncomes = incomes.Where(r => !IsPerson(r.AccountId, accounts)).ToList();
        var expenseCategories = ByCategory(expenses, categories);
        var incomeCategories = ByCategory(realIncomes, categories);

        return new MonthlySummaryResponse(
            year,
            month,
            totalIncome,
            totalExpense,
            peopleDeduction,
            totalIncome - totalExpense,
            ByAccount(expenses, incomes, accounts, scope),
            expenseCategories,
            incomeCategories,
            ByGroup(expenseCategories, categories),
            ByGroup(incomeCategories, categories));
    }

    // Expense in a Person account = she paid for you; income = you paid for her. Every Person account comes in,
    // the biggest balances (either way) first. People are never cards: the calendar month
    public async Task<PeopleBalanceResponse> GetPeopleBalanceAsync(Guid userId, int year, int month)
    {
        var (from, to) = MonthBounds(year, month);

        var people = await _accountRepository.GetAllByUserIdAsync(userId, AccountType.Person);
        var scope = MonthScope.Calendar(from, to);
        var expenses = await ExpensesAsync(userId, scope);
        var incomes = await _incomeRepository.GetTotalsAsync(userId, scope);
        var ledger = (await _accountRepository.GetPeopleLedgerAsync(userId, from, to)).ToDictionary(r => r.AccountId);

        var balances = people
            .Select(person =>
            {
                var paid = expenses.Where(r => r.AccountId == person.Id).ToList();
                var received = incomes.Where(r => r.AccountId == person.Id).ToList();
                var paidForYou = paid.Sum(r => r.Total);
                var youPaid = received.Sum(r => r.Total);
                var balance = paidForYou - youPaid;
                var row = ledger.GetValueOrDefault(person.Id);
                var settled = (row?.Sent ?? 0) - (row?.Received ?? 0);
                var carriedOver = row?.OwedBefore ?? 0;
                return new PersonBalanceResponse(
                    person.Id, person.Name, paidForYou, paid.Sum(r => r.Count),
                    youPaid, received.Sum(r => r.Count), balance,
                    settled, carriedOver, carriedOver + balance - settled, person.PixKey);
            })
            .OrderByDescending(p => Math.Abs(p.Pending))
            .ThenBy(p => p.Name)
            .ToList();

        return new PeopleBalanceResponse(year, month, balances.Sum(p => p.Balance), balances, balances.Sum(p => p.Pending));
    }

    // Each month with the same rules as the monthly summary; the account columns are the accounts that spent
    // something in the year, and the expenses by category group month by month. One query of expenses and one of
    // incomes per month
    public async Task<YearlySummaryResponse> GetYearlyAsync(Guid userId, int year)
    {
        MonthBounds(year, 1);
        var calendar = await _invoicePeriodService.GetCalendarAsync(userId);
        var accounts = (await _accountRepository.GetAllByUserIdAsync(userId)).ToDictionary(a => a.Id);
        var categories = (await _categoryRepository.GetAllByUserIdAsync(userId)).ToDictionary(c => c.Id);

        var months = new List<MonthTotalsResponse>();
        var categoryLines = new List<(int Month, CategorySummaryResponse Line)>();
        var spentByAccount = new Dictionary<Guid, decimal>();
        for (var month = 1; month <= 12; month++)
        {
            var scope = calendar.Month(year, month);
            var expenses = await ExpensesAsync(userId, scope);
            var incomes = await _incomeRepository.GetTotalsAsync(userId, scope);
            var (income, expense, deduction) = Totals(expenses, incomes, accounts);

            var byAccount = expenses
                .GroupBy(r => r.AccountId)
                .Where(g => accounts.ContainsKey(g.Key))
                .Select(g => new AccountExpenseResponse(g.Key, g.Sum(r => r.Total)))
                .Where(a => a.Expense != 0)
                .OrderByDescending(a => a.Expense)
                .ToList();
            foreach (var account in byAccount)
            {
                spentByAccount[account.AccountId] = spentByAccount.GetValueOrDefault(account.AccountId) + account.Expense;
            }

            months.Add(new MonthTotalsResponse(month, income, expense, deduction, income - expense, byAccount));
            categoryLines.AddRange(ByCategory(expenses, categories).Select(line => (month, line)));
        }

        var columns = spentByAccount
            .Select(pair => new YearAccountResponse(pair.Key, accounts[pair.Key].Name, accounts[pair.Key].Type, pair.Value))
            .OrderByDescending(a => a.Expense)
            .ThenBy(a => a.Name)
            .ToList();
        var totalIncome = months.Sum(m => m.Income);
        var totalExpense = months.Sum(m => m.Expense);

        return new YearlySummaryResponse(
            year, totalIncome, totalExpense, months.Sum(m => m.PeopleDeduction), totalIncome - totalExpense, columns, months,
            ByGroupInYear(categoryLines, categories));
    }

    // The expenses of the period with the refunds already deducted: each refund becomes a negative row in the
    // category of what it refunds (Count 0: it is not one more expense)
    private async Task<IReadOnlyList<SummaryRow>> ExpensesAsync(Guid userId, MonthScope scope)
    {
        var expenses = await _expenseRepository.GetTotalsAsync(userId, scope);
        var refunds = await _incomeRepository.GetRefundsAsync(userId, scope);
        return refunds.Count == 0 ? expenses : [.. expenses, .. refunds.SelectMany(RefundRows)];
    }

    // A refund deducts from the expense's category; of a mixed purchase, from each item in proportion (the
    // cents left by the rounding go to the last item, so the parts add up to the refund)
    private static IEnumerable<SummaryRow> RefundRows(RefundRow refund)
    {
        if (refund.Items.Count == 0 || refund.ExpenseAmount <= 0)
        {
            yield return new SummaryRow(refund.AccountId, refund.CategoryId, -refund.Amount, 0);
            yield break;
        }

        var left = refund.Amount;
        for (var i = 0; i < refund.Items.Count; i++)
        {
            var item = refund.Items[i];
            var share = i == refund.Items.Count - 1
                ? left
                : Math.Round(refund.Amount * item.Amount / refund.ExpenseAmount, 2, MidpointRounding.AwayFromZero);
            left -= share;
            yield return new SummaryRow(refund.AccountId, item.CategoryId, -share, 0);
        }
    }

    // Income in a Person account = you paid for that person: it doesn't count as income, it deducts from the
    // expenses. Returns the income, the expenses already deducted and the deduction
    private static (decimal Income, decimal Expense, decimal PeopleDeduction) Totals(
        IReadOnlyList<SummaryRow> expenses, IReadOnlyList<SummaryRow> incomes, Dictionary<Guid, Account> accounts)
    {
        var deduction = incomes.Where(r => IsPerson(r.AccountId, accounts)).Sum(r => r.Total);
        var income = incomes.Where(r => !IsPerson(r.AccountId, accounts)).Sum(r => r.Total);
        return (income, expenses.Sum(r => r.Total) - deduction, deduction);
    }

    private static bool IsPerson(Guid accountId, Dictionary<Guid, Account> accounts) =>
        accounts.TryGetValue(accountId, out var account) && account.Type == AccountType.Person;

    // First and last day of the month
    private static (DateOnly From, DateOnly To) MonthBounds(int year, int month)
    {
        if (year is < 2000 or > 2100 || month is < 1 or > 12)
        {
            throw new ArgumentException("Invalid month.");
        }

        var from = new DateOnly(year, month, 1);
        return (from, from.AddMonths(1).AddDays(-1));
    }

    // Accounts with some movement in the month, the ones that spent the most first; a card with its invoice period
    private static List<AccountSummaryResponse> ByAccount(
        IReadOnlyList<SummaryRow> expenses, IReadOnlyList<SummaryRow> incomes, Dictionary<Guid, Account> accounts,
        MonthScope scope)
    {
        var periods = scope.Periods.ToDictionary(p => p.AccountId);
        return expenses.Select(r => r.AccountId)
            .Concat(incomes.Select(r => r.AccountId))
            .Distinct()
            .Where(accounts.ContainsKey)
            .Select(id => new AccountSummaryResponse(
                id,
                accounts[id].Name,
                accounts[id].Type,
                incomes.Where(r => r.AccountId == id).Sum(r => r.Total),
                expenses.Where(r => r.AccountId == id).Sum(r => r.Total),
                periods.GetValueOrDefault(id)?.From,
                periods.GetValueOrDefault(id)?.To))
            .OrderByDescending(a => a.Expense)
            .ThenBy(a => a.Name)
            .ToList();
    }

    // The same category in different accounts becomes one line; the biggest first
    private static List<CategorySummaryResponse> ByCategory(
        IEnumerable<SummaryRow> rows, Dictionary<Guid, Category> categories)
    {
        return rows
            .GroupBy(r => r.CategoryId)
            .Select(g =>
            {
                var category = g.Key.HasValue ? categories.GetValueOrDefault(g.Key.Value) : null;
                return new CategorySummaryResponse(
                    g.Key, category?.Name, category?.ParentId, g.Sum(r => r.Total), g.Sum(r => r.Count));
            })
            .OrderByDescending(c => c.Total)
            .ThenBy(c => c.Name)
            .ToList();
    }

    // The category lines of each month added up by group and by category, with the 12 months of each
    private static List<YearCategoryGroupResponse> ByGroupInYear(
        List<(int Month, CategorySummaryResponse Line)> lines, Dictionary<Guid, Category> categories)
    {
        static decimal[] Months(IEnumerable<(int Month, CategorySummaryResponse Line)> rows)
        {
            var months = new decimal[12];
            foreach (var (month, line) in rows)
            {
                months[month - 1] += line.Total;
            }
            return months;
        }

        return lines
            .GroupBy(l => GroupOf(l.Line))
            .Select(g =>
            {
                var group = g.Key.HasValue ? categories.GetValueOrDefault(g.Key.Value) : null;
                var subs = g
                    .GroupBy(l => l.Line.CategoryId)
                    .Select(c => new YearCategoryResponse(c.Key, c.First().Line.Name, c.Sum(l => l.Line.Total), Months(c)))
                    .OrderByDescending(c => c.Total)
                    .ThenBy(c => c.Name)
                    .ToList();
                return new YearCategoryGroupResponse(
                    g.Key, group?.Name, group?.Color, g.Sum(l => l.Line.Total), Months(g), subs);
            })
            .OrderByDescending(g => g.Total)
            .ThenBy(g => g.Name)
            .ToList();
    }

    // The group of a line: its parent category, or itself when it has none (null = without category)
    private static Guid? GroupOf(CategorySummaryResponse line) => line.ParentId ?? line.CategoryId;

    // The category lines added up by their group; the lines keep their order (the biggest first)
    private static List<CategoryGroupResponse> ByGroup(
        IReadOnlyList<CategorySummaryResponse> lines, Dictionary<Guid, Category> categories)
    {
        return lines
            .GroupBy(GroupOf)
            .Select(g =>
            {
                var group = g.Key.HasValue ? categories.GetValueOrDefault(g.Key.Value) : null;
                return new CategoryGroupResponse(
                    g.Key, group?.Name, group?.Color, g.Sum(l => l.Total), g.Sum(l => l.Count), g.ToList());
            })
            .OrderByDescending(g => g.Total)
            .ThenBy(g => g.Name)
            .ToList();
    }
}
