namespace Finance.Features.Summary;

// One month in the year summary (a row of the spreadsheet's year tab). Same rules as the monthly summary:
// Expense = expenses of every account - PeopleDeduction; Remaining = Income - Expense.
// Accounts: expenses by account in the month, only the ones that spent something
public record MonthTotalsResponse(
    int Month,
    decimal Income,
    decimal Expense,
    decimal PeopleDeduction,
    decimal Remaining,
    IReadOnlyList<AccountExpenseResponse> Accounts
);
