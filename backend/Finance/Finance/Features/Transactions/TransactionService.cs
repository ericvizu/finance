using Finance.Shared;

namespace Finance.Features.Transactions;

// Unified list of expenses, incomes and transfers (read only: creating and editing stay in their own endpoints)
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

    public async Task<TransactionTotalResponse> GetTotalByUserIdAsync(Guid userId, TransactionListFilter filter)
    {
        filter.Validate();
        return await _repository.GetTotalByUserIdAsync(userId, filter);
    }
}
