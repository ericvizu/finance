using Finance.DTOs.Common;
using Finance.DTOs.Transaction;

namespace Finance.Interfaces;

public interface ITransactionService
{
    Task<PagedResponse<TransactionResponse>> GetAllByUserIdAsync(
        Guid userId, TransactionListFilter filter, PaginationQuery pagination);
}
