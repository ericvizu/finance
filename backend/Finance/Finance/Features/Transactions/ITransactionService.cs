using Finance.Shared;

namespace Finance.Features.Transactions;

public interface ITransactionService
{
    Task<PagedResponse<TransactionResponse>> GetAllByUserIdAsync(
        Guid userId, TransactionListFilter filter, PaginationQuery pagination);
}
