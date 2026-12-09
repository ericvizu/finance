using Finance.Entities;
using Finance.Features.Invoices;
using Finance.Features.Summary;
using Finance.Shared;

namespace Finance.Features.Expenses;

public interface IExpenseRepository
{
    Task<Expense?> GetByIdAsync(Guid id, Guid userId);
    Task<(IReadOnlyList<Expense> Items, int TotalCount)> GetPagedByUserIdAsync(
        Guid userId, TransactionFilter filter, int page, int pageSize);
    Task<IEnumerable<Expense>> GetByAccountIdAsync(Guid accountId, Guid userId);
    void Add(Expense expense);
    void Remove(Expense expense);
    // Items with their ids already set, added to an expense that is already saved
    void AddItems(IEnumerable<ExpenseItem> items);
    // Totals by account and category in the period; a mixed purchase counts by its items
    Task<IReadOnlyList<SummaryRow>> GetTotalsAsync(Guid userId, MonthScope scope);
    
    Task<bool> SaveChangesAsync();
}