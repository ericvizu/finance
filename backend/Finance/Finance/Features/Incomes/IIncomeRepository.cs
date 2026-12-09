using Finance.Entities;
using Finance.Features.Invoices;
using Finance.Features.Summary;
using Finance.Shared;

namespace Finance.Features.Incomes;

public interface IIncomeRepository
{
    Task<Income?> GetByIdAsync(Guid id, Guid userId);
    Task<(IReadOnlyList<Income> Items, int TotalCount)> GetPagedByUserIdAsync(
        Guid userId, TransactionFilter filter, int page, int pageSize);
    Task<IEnumerable<Income>> GetByAccountIdAsync(Guid accountId, Guid userId);
    // The income of a payslip is changed only through the payslip
    Task<bool> IsGeneratedByPayslipAsync(Guid incomeId);
    // A refund with its expense and the other refunds of that expense
    Task<Income?> GetRefundByIdAsync(Guid id, Guid userId);
    void Add(Income income);
    void Remove(Income income);
    // Totals by account and category in the period (refunds left out: they are not income)
    Task<IReadOnlyList<SummaryRow>> GetTotalsAsync(Guid userId, MonthScope scope);
    // Refunds dated in the period, with what they refund
    Task<IReadOnlyList<RefundRow>> GetRefundsAsync(Guid userId, MonthScope scope);

    Task<bool> SaveChangesAsync();
}
