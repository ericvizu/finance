namespace Finance.Features.Transactions;

public interface ITransactionRepository
{
    Task<(IReadOnlyList<TransactionResponse> Items, int TotalCount)> GetPagedByUserIdAsync(
        Guid userId, TransactionListFilter filter, int page, int pageSize);
    // Sums of everything the filters bring (all pages), by kind
    Task<TransactionTotalResponse> GetTotalByUserIdAsync(Guid userId, TransactionListFilter filter);
}
