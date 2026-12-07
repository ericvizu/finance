using Finance.Enums;

namespace Finance.Features.Transactions;

// One line of the unified list: an expense or an income, with the account and category names
// so the client can show the list without looking them up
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
    int ItemCount // items of a mixed purchase (0 for regular expenses and incomes); the categories are in the items
);
