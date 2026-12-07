namespace Finance.Features.Summary;

// The year month by month: GET api/summary/yearly?year=2026. Months always has the 12 months (zeros when
// nothing happened); Accounts are the columns (accounts that spent something in the year, the most first).
// The totals follow the monthly rules: incomes in Person accounts deduct from the expenses.
// ExpenseGroups: what went out by category group, month by month (the groups that spent in the year, the
// most first); like the monthly categories, they add up to TotalExpense + PeopleDeduction
public record YearlySummaryResponse(
    int Year,
    decimal TotalIncome,
    decimal TotalExpense,
    decimal PeopleDeduction,
    decimal Remaining,
    IReadOnlyList<YearAccountResponse> Accounts,
    IReadOnlyList<MonthTotalsResponse> Months,
    IReadOnlyList<YearCategoryGroupResponse> ExpenseGroups
);
