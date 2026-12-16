namespace Finance.Features.Expenses;

public record ExpenseItemResponse(
    Guid Id,
    Guid? CategoryId, // null only when the category was deleted after the item was saved
    decimal Amount,
    string? Description,
    Guid? TagId = null,
    int Quantity = 1 // units of the item (2 Cocas)
);
