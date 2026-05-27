namespace Finance.DTOs.Expense;

public record ExpenseResponse(
    Guid Id,
    decimal Amount,
    string Description,
    DateTime CreatedAt
);