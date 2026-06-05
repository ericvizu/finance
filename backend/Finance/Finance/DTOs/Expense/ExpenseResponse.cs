namespace Finance.DTOs.Expense;

public record ExpenseResponse(
    Guid Id,
    Guid AccountId,
    decimal Amount,
    string Description,
    DateOnly DateSpent,
    DateTime CreatedAt
);