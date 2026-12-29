using Finance.Features.Invoices;
using Finance.Shared;

namespace Finance.Features.Transactions;

// Unified list of expenses, incomes and transfers (read only: creating and editing stay in their own endpoints)
public class TransactionService : ITransactionService
{
    private readonly ITransactionRepository _repository;
    private readonly IInvoicePeriodService _invoicePeriodService;

    public TransactionService(ITransactionRepository repository, IInvoicePeriodService invoicePeriodService)
    {
        _repository = repository;
        _invoicePeriodService = invoicePeriodService;
    }

    public async Task<PagedResponse<TransactionResponse>> GetAllByUserIdAsync(
        Guid userId, TransactionListFilter filter, PaginationQuery pagination)
    {
        filter.Validate();
        filter.ValidateMonth();
        var scope = await ScopeAsync(userId, filter);
        var (items, totalCount) = await _repository.GetPagedByUserIdAsync(
            userId, filter, scope, pagination.Page, pagination.PageSize);

        var totalPages = (int)Math.Ceiling(totalCount / (double)pagination.PageSize);
        return new PagedResponse<TransactionResponse>(items, pagination.Page, pagination.PageSize, totalCount, totalPages);
    }

    public async Task<TransactionTotalResponse> GetTotalByUserIdAsync(Guid userId, TransactionListFilter filter)
    {
        filter.Validate();
        filter.ValidateMonth();
        return await _repository.GetTotalByUserIdAsync(userId, filter, await ScopeAsync(userId, filter));
    }

    private async Task<MonthScope?> ScopeAsync(Guid userId, TransactionListFilter filter)
    {
        if (filter.Year is not { } year || filter.Month is not { } month)
        {
            return null;
        }

        return (await _invoicePeriodService.GetCalendarAsync(userId)).Month(year, month);
    }
}