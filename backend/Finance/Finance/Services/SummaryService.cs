using Finance.DTOs.Summary;
using Finance.Entities;
using Finance.Enums;
using Finance.Interfaces;

namespace Finance.Services;

// Summaries for the Month screen: totals of the month by account and by category
public class SummaryService : ISummaryService
{
    private readonly IExpenseRepository _expenseRepository;
    private readonly IIncomeRepository _incomeRepository;
    private readonly IAccountRepository _accountRepository;
    private readonly ICategoryRepository _categoryRepository;

    public SummaryService(
        IExpenseRepository expenseRepository,
        IIncomeRepository incomeRepository,
        IAccountRepository accountRepository,
        ICategoryRepository categoryRepository)
    {
        _expenseRepository = expenseRepository;
        _incomeRepository = incomeRepository;
        _accountRepository = accountRepository;
        _categoryRepository = categoryRepository;
    }

    public async Task<MonthlySummaryResponse> GetMonthlyAsync(Guid userId, int year, int month)
    {
        if (year is < 2000 or > 2100 || month is < 1 or > 12)
        {
            throw new ArgumentException("Invalid month.");
        }

        var from = new DateOnly(year, month, 1);
        var to = from.AddMonths(1).AddDays(-1);

        var expenses = await _expenseRepository.GetTotalsAsync(userId, from, to);
        var incomes = await _incomeRepository.GetTotalsAsync(userId, from, to);
        var accounts = (await _accountRepository.GetAllByUserIdAsync(userId)).ToDictionary(a => a.Id);
        var categories = (await _categoryRepository.GetAllByUserIdAsync(userId)).ToDictionary(c => c.Id);

        // Income in a Person account = you paid for that person: it deducts from the expenses
        bool IsPerson(Guid accountId) => accounts.TryGetValue(accountId, out var a) && a.Type == AccountType.Person;
        var realIncomes = incomes.Where(r => !IsPerson(r.AccountId)).ToList();

        var totalIncome = realIncomes.Sum(r => r.Total);
        var peopleDeduction = incomes.Where(r => IsPerson(r.AccountId)).Sum(r => r.Total);
        var totalExpense = expenses.Sum(r => r.Total) - peopleDeduction;

        return new MonthlySummaryResponse(
            year,
            month,
            totalIncome,
            totalExpense,
            peopleDeduction,
            totalIncome - totalExpense,
            ByAccount(expenses, incomes, accounts),
            ByCategory(expenses, categories),
            ByCategory(realIncomes, categories));
    }

    // Accounts with some movement in the month, the ones that spent the most first
    private static List<AccountSummaryResponse> ByAccount(
        IReadOnlyList<SummaryRow> expenses, IReadOnlyList<SummaryRow> incomes, Dictionary<Guid, Account> accounts)
    {
        return expenses.Select(r => r.AccountId)
            .Concat(incomes.Select(r => r.AccountId))
            .Distinct()
            .Where(accounts.ContainsKey)
            .Select(id => new AccountSummaryResponse(
                id,
                accounts[id].Name,
                accounts[id].Type,
                incomes.Where(r => r.AccountId == id).Sum(r => r.Total),
                expenses.Where(r => r.AccountId == id).Sum(r => r.Total)))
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
}
