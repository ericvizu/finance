using Finance.DTOs.Common;
using Finance.Entities;

namespace Finance.Interfaces;

public interface IIncomeRepository
{
    Task<Income?> GetByIdAsync(Guid id, Guid userId);
    Task<(IReadOnlyList<Income> Items, int TotalCount)> GetPagedByUserIdAsync(
        Guid userId, TransactionFilter filter, int page, int pageSize);
    Task<IEnumerable<Income>> GetByAccountIdAsync(Guid accountId, Guid userId);
    void Add(Income income);
    void Remove(Income income);

    Task<bool> SaveChangesAsync();
}
