namespace Finance.Features.Expenses;

public record ExpenseResponse(
    Guid Id,
    Guid AccountId,
    Guid? CategoryId,
    decimal Amount,
    string Description,
    DateOnly Date,
    DateTime CreatedAt,
    IReadOnlyList<ExpenseItemResponse> Items, // empty for a regular expense
    Guid? InstallmentId = null, // only an installment of a purchase: the purchase,
    int? InstallmentNumber = null, // which installment this is
    int? InstallmentCount = null, // and how many there are ("4 de 6")
    decimal RefundedAmount = 0, // refunds already given back for it (estornos)
    Guid? TagId = null, // what was bought (Coca); null on an expense with items (each item has its own)
    int Quantity = 1 // units bought (3 pães de queijo); 1 on an expense with items (each item has its own)
);