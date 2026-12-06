using Finance.DTOs.Common;
using Finance.DTOs.Summary;
using Finance.Entities;

namespace Finance.Interfaces;

public interface IIncomeRepository
{
    Task<Income?> GetByIdAsync(Guid id, Guid userId);
    Task<(IReadOnlyList<Income> Items, int TotalCount)> GetPagedByUserIdAsync(
        Guid userId, TransactionFilter filter, int page, int pageSize);
    Task<IEnumerable<Income>> GetByAccountIdAsync(Guid accountId, Guid userId);
    // The income of a payslip is changed only through the payslip
    Task<bool> IsGeneratedByPayslipAsync(Guid incomeId);
    void Add(Income income);
    void Remove(Income income);
    // Totals by account and category in the period
    Task<IReadOnlyList<SummaryRow>> GetTotalsAsync(Guid userId, DateOnly from, DateOnly to);

    Task<bool> SaveChangesAsync();
}
