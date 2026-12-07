namespace Finance.Features.Expenses;

public record ExpenseResponse(
    Guid Id,
    Guid AccountId,
    Guid? CategoryId,
    decimal Amount,
    string Description,
    DateOnly Date,
    DateTime CreatedAt,
    IReadOnlyList<ExpenseItemResponse> Items // empty for a regular expense
);