using Finance.DTOs.Common;
using Finance.Entities;

namespace Finance.Interfaces;

public interface IExpenseRepository
{
    Task<Expense?> GetByIdAsync(Guid id, Guid userId);
    Task<IEnumerable<Expense>> GetAllByUserIdAsync(Guid userId, TransactionFilter filter);
    Task<IEnumerable<Expense>> GetByAccountIdAsync(Guid accountId, Guid userId);
    void Add(Expense expense);
    void Remove(Expense expense);
    
    Task<bool> SaveChangesAsync();
}