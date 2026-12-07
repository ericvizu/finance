namespace Finance.Features.Accounts;

// Balance = InitialBalance + TotalIncome - TotalExpense
public record AccountBalanceResponse(
    Guid AccountId,
    decimal InitialBalance,
    decimal TotalIncome,
    decimal TotalExpense,
    decimal Balance
);
