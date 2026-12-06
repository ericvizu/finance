namespace Finance.DTOs.Account;

public record AccountResponse(
    Guid Id,
    string Name,
    decimal InitialBalance,
    DateTime CreatedAt
);