namespace Finance.Features.Summary;

// Summary of one month: the "Restante" column of the spreadsheet and the main screen of the frontend.
// Refunds (estornos) are not income: they deduct from the expenses, in the category of what they refund.
// Incomes in Person accounts don't count as income: they deduct from the expenses (PeopleDeduction), so
// TotalExpense = expenses of every account - PeopleDeduction, and Remaining = TotalIncome - TotalExpense.
// ExpenseCategories add up to TotalExpense + PeopleDeduction (mixed purchases count by their items);
// IncomeCategories leave Person accounts out, like TotalIncome. ExpenseGroups and IncomeGroups are the same
// lines added up by their group (parent category), the biggest first
public record MonthlySummaryResponse(
    int Year,
    int Month,
    decimal TotalIncome,
    decimal TotalExpense,
    decimal PeopleDeduction,
    decimal Remaining,
    IReadOnlyList<AccountSummaryResponse> Accounts,
    IReadOnlyList<CategorySummaryResponse> ExpenseCategories,
    IReadOnlyList<CategorySummaryResponse> IncomeCategories,
    IReadOnlyList<CategoryGroupResponse> ExpenseGroups,
    IReadOnlyList<CategoryGroupResponse> IncomeGroups
);
