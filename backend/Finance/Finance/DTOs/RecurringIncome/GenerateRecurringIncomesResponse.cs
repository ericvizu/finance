namespace Finance.DTOs.RecurringIncome;

// Result of POST api/recurringincome/generate: what was created now (empty when everything was up to date)
public record GenerateRecurringIncomesResponse(
    int IncomesCreated,
    int PayslipsCreated,
    IReadOnlyList<GeneratedRecurringIncomeResponse> Items
);
