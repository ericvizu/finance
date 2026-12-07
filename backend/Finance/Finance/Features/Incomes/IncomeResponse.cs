namespace Finance.Features.Incomes;

public record IncomeResponse(
    Guid Id,
    Guid AccountId,
    Guid? CategoryId,
    decimal Amount,
    string Description,
    DateOnly Date,
    DateTime CreatedAt,
    Guid? RecurringIncomeId = null // the recurring income that generated it, if any
);
