namespace Finance.Features.RecurringExpenses;

public record RecurringExpenseResponse(
    Guid Id,
    string Description,
    decimal Amount,
    int DayOfMonth,
    Guid AccountId,
    Guid? CategoryId,
    DateOnly StartMonth,      // first day of the month
    DateOnly? EndMonth,
    DateOnly? LastGeneratedMonth,
    bool IsActive,            // no end, or the end month hasn't passed
    DateTime CreatedAt
);
