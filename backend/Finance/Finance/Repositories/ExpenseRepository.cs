using Finance.DTOs.Common;
using Finance.Data;
using Finance.Entities;
using Finance.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Finance.Repositories;

public class ExpenseRepository : IExpenseRepository
{
    private readonly AppDbContext _context;

    public ExpenseRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Expense?> GetByIdAsync(Guid id, Guid userId)
    {
        return await _context.Expenses
            .Include(e => e.Items)
            .FirstOrDefaultAsync(e => e.Id == id && e.UserId == userId);
    }

    // Each filter is applied only when informed; returns one page plus the total of matching rows
    public async Task<(IReadOnlyList<Expense> Items, int TotalCount)> GetPagedByUserIdAsync(
        Guid userId, TransactionFilter filter, int page, int pageSize)
    {
        var query = _context.Expenses
            .AsNoTracking()
            .Include(e => e.Items)
            .Where(e => e.UserId == userId);

        if (filter.From.HasValue)
            query = query.Where(e => e.Date >= filter.From.Value);
        if (filter.To.HasValue)
            query = query.Where(e => e.Date <= filter.To.Value);
        if (filter.AccountId.HasValue)
            query = query.Where(e => e.AccountId == filter.AccountId.Value);
        // The category of a mixed purchase is in its items
        if (filter.CategoryId.HasValue)
            query = query.Where(e => e.CategoryId == filter.CategoryId.Value
                || e.Items.Any(i => i.CategoryId == filter.CategoryId.Value));

        var totalCount = await query.CountAsync();

        // Stable order (date, then creation, then id) so items don't jump between pages
        var items = await query
            .OrderByDescending(e => e.Date)
            .ThenByDescending(e => e.CreatedAt)
            .ThenBy(e => e.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task<IEnumerable<Expense>> GetByAccountIdAsync(Guid accountId, Guid userId)
    {
        return await _context.Expenses
            .AsNoTracking()
            .Include(e => e.Items)
            .Where(e => e.UserId == userId && e.AccountId == accountId)
            .OrderByDescending(e => e.Date)
            .ToListAsync();
    }

    public void Add(Expense expense)
    {
        _context.Expenses.Add(expense);
    }

    public void Remove(Expense expense)
    {
        _context.Expenses.Remove(expense);
    }

    public void AddItems(IEnumerable<ExpenseItem> items)
    {
        // A key set by hand on a tracked expense's new item would make EF Core assume the row exists
        // (UPDATE instead of INSERT); marking them as Added avoids that
        _context.ExpenseItems.AddRange(items);
    }

    public async Task<bool> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync() > 0;
    }
}