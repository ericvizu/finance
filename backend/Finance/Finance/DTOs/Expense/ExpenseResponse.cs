namespace Finance.DTOs.Expense;

public record ExpenseResponse(
    Guid Id,
    Guid AccountId,
    Guid? CategoryId,
    decimal Amount,
    string Description,
    DateOnly Date,
    DateTime CreatedAt
);