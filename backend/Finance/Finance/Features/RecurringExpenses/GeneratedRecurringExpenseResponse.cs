namespace Finance.Features.RecurringExpenses;

// One month generated from a recurring expense
public record GeneratedRecurringExpenseResponse(
    Guid RecurringExpenseId,
    string Description,
    int Year,
    int Month,
    Guid ExpenseId,
    decimal Amount
);
