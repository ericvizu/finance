namespace Finance.Features.Accounts;

// Balance = InitialBalance + TotalIncome - TotalExpense + TotalTransferIn - TotalTransferOut
// (transfers move money between the user's accounts: they change the balances but aren't income or expense)
public record AccountBalanceResponse(
    Guid AccountId,
    decimal InitialBalance,
    decimal TotalIncome,
    decimal TotalExpense,
    decimal TotalTransferIn,
    decimal TotalTransferOut,
    decimal Balance
);
