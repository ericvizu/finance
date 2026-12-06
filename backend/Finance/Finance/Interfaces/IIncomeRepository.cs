using Finance.DTOs.Common;
using Finance.Entities;

namespace Finance.Interfaces;

public interface IIncomeRepository
{
    Task<Income?> GetByIdAsync(Guid id, Guid userId);
    Task<IEnumerable<Income>> GetAllByUserIdAsync(Guid userId, TransactionFilter filter);
    Task<IEnumerable<Income>> GetByAccountIdAsync(Guid accountId, Guid userId);
    void Add(Income income);
    void Remove(Income income);

    Task<bool> SaveChangesAsync();
}
