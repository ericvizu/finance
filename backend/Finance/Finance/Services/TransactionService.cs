using Finance.DTOs.Common;
using Finance.DTOs.Transaction;
using Finance.Interfaces;

namespace Finance.Services;

// Unified list of expenses and incomes (read only: creating and editing stay in the expense and income endpoints)
public class TransactionService : ITransactionService
{
    private readonly ITransactionRepository _repository;

    public TransactionService(ITransactionRepository repository)
    {
        _repository = repository;
    }

    public async Task<PagedResponse<TransactionResponse>> GetAllByUserIdAsync(
        Guid userId, TransactionListFilter filter, PaginationQuery pagination)
    {
        filter.Validate();
        var (items, totalCount) = await _repository.GetPagedByUserIdAsync(
            userId, filter, pagination.Page, pagination.PageSize);

        var totalPages = (int)Math.Ceiling(totalCount / (double)pagination.PageSize);
        return new PagedResponse<TransactionResponse>(items, pagination.Page, pagination.PageSize, totalCount, totalPages);
    }
}
