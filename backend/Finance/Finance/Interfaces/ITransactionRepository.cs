using Finance.DTOs.Transaction;

namespace Finance.Interfaces;

public interface ITransactionRepository
{
    Task<(IReadOnlyList<TransactionResponse> Items, int TotalCount)> GetPagedByUserIdAsync(
        Guid userId, TransactionListFilter filter, int page, int pageSize);
}
