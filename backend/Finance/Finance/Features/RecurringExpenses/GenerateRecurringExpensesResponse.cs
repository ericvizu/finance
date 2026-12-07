namespace Finance.Features.RecurringExpenses;

// Result of POST api/recurringexpense/generate: what was created now (empty when everything was up to date)
public record GenerateRecurringExpensesResponse(
    int ExpensesCreated,
    IReadOnlyList<GeneratedRecurringExpenseResponse> Items
);
