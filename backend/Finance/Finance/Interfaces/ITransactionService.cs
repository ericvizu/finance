using Finance.DTOs.Transaction;
using Finance.Shared;

namespace Finance.Interfaces;

public interface ITransactionService
{
    Task<PagedResponse<TransactionResponse>> GetAllByUserIdAsync(
        Guid userId, TransactionListFilter filter, PaginationQuery pagination);
}
