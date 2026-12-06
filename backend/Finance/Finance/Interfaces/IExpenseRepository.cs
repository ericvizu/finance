using Finance.DTOs.Common;
using Finance.Entities;

namespace Finance.Interfaces;

public interface IExpenseRepository
{
    Task<Expense?> GetByIdAsync(Guid id, Guid userId);
    Task<(IReadOnlyList<Expense> Items, int TotalCount)> GetPagedByUserIdAsync(
        Guid userId, TransactionFilter filter, int page, int pageSize);
    Task<IEnumerable<Expense>> GetByAccountIdAsync(Guid accountId, Guid userId);
    void Add(Expense expense);
    void Remove(Expense expense);
    
    Task<bool> SaveChangesAsync();
}