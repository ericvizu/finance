namespace Finance.Features.Transactions;

public interface ITransactionRepository
{
    Task<(IReadOnlyList<TransactionResponse> Items, int TotalCount)> GetPagedByUserIdAsync(
        Guid userId, TransactionListFilter filter, int page, int pageSize);
}
