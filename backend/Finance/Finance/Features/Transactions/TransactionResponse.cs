using Finance.Enums;

namespace Finance.Features.Transactions;

// One line of the unified list: an expense, an income or a transfer, with the account and category names
// so the client can show the list without looking them up. A transfer leaves AccountId and arrives in ToAccountId
public record TransactionResponse(
    Guid Id,
    TransactionType Type,
    Guid AccountId,
    string AccountName,
    Guid? CategoryId,
    string? CategoryName,
    decimal Amount, // always positive; the type says whether it goes out or comes in
    string Description,
    DateOnly Date,
    DateTime CreatedAt,
    int ItemCount, // items of a mixed purchase (0 for regular expenses and incomes); the categories are in the items
    Guid? ToAccountId = null, // only transfers: the account the money arrived in
    string? ToAccountName = null,
    Guid? InstallmentId = null, // only an installment of a purchase: the purchase,
    int? InstallmentNumber = null, // which installment this is
    int? InstallmentCount = null, // and how many there are ("4 de 6")
    Guid? RefundOfExpenseId = null, // only an income that is a refund: the expense it gives money back for
    decimal RefundedAmount = 0, // only expenses: what was already refunded of it
    Guid? TagId = null, // only expenses without items: what was bought (Coca)
    string? TagName = null,
    int Quantity = 1 // only expenses without items: how many units were bought (3 pães de queijo)
);
