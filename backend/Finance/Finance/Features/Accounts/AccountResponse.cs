using Finance.Enums;

namespace Finance.Features.Accounts;

public record AccountResponse(
    Guid Id,
    string Name,
    AccountType Type,
    decimal InitialBalance,
    DateTime CreatedAt,
    string? PixKey = null
);