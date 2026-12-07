namespace Finance.Features.Summary;

// What went out of one account in a month (a cell of the account columns in the year table)
public record AccountExpenseResponse(Guid AccountId, decimal Expense);
