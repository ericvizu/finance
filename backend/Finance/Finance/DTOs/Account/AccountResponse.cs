using Finance.Enums;

namespace Finance.DTOs.Account;

public record AccountResponse(
    Guid Id,
    string Name,
    AccountType Type,
    decimal InitialBalance,
    DateTime CreatedAt
);