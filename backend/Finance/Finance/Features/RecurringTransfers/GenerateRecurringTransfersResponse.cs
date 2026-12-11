namespace Finance.Features.RecurringTransfers;

// Result of POST api/recurringtransfer/generate: what was created now (empty when everything was up to date)
public record GenerateRecurringTransfersResponse(
    int TransfersCreated,
    IReadOnlyList<GeneratedRecurringTransferResponse> Items
);

// One month generated from a recurring transfer
public record GeneratedRecurringTransferResponse(
    Guid RecurringTransferId,
    string Description,
    int Year,
    int Month,
    Guid TransferId,
    decimal Amount
);

// What a recurring income brought in a month: the sum of its incomes dated in it (the generated income, or the net
// of its salary's payslips) and the day the last one arrived
public record IncomeOfMonth(decimal Amount, DateOnly LastDate);
