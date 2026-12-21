namespace Finance.Features.Accounts;

// Balance = InitialBalance + TotalIncome - TotalExpense + TotalTransferIn - TotalTransferOut, counting only what is
// dated up to today (Brasília). Transfers move money between the user's accounts: they change the balances but
// aren't income or expense. Upcoming = how the balance will still change with what is dated after today (future
// installments of a card: negative)
public record AccountBalanceResponse(
    Guid AccountId,
    decimal InitialBalance,
    decimal TotalIncome,
    decimal TotalExpense,
    decimal TotalTransferIn,
    decimal TotalTransferOut,
    decimal Balance,
    decimal Upcoming
);
