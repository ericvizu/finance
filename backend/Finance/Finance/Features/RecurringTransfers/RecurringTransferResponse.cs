namespace Finance.Features.RecurringTransfers;

public record RecurringTransferResponse(
    Guid Id,
    string Description,
    decimal? Amount,                  // null when it takes the recurring income's amount
    Guid? RecurringIncomeId,
    string? RecurringIncomeDescription,
    decimal EstimatedAmount,          // Amount, or what the recurring income is expected to bring (its amount or the salary's net)
    int DayOfMonth,
    Guid FromAccountId,
    Guid ToAccountId,
    DateOnly StartMonth,              // first day of the month
    DateOnly? EndMonth,
    DateOnly? LastGeneratedMonth,
    bool IsActive,                    // no end, or the end month hasn't passed
    DateTime CreatedAt
);
