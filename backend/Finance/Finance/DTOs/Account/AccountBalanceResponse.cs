namespace Finance.DTOs.Account;

// Balance = InitialBalance + TotalIncome - TotalExpense
public record AccountBalanceResponse(
    Guid AccountId,
    decimal InitialBalance,
    decimal TotalIncome,
    decimal TotalExpense,
    decimal Balance
);
