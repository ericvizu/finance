using Finance.Data;
using Finance.Entities;
using Finance.Features.Invoices;
using Finance.Features.Summary;
using Finance.Shared;
using Microsoft.EntityFrameworkCore;

namespace Finance.Features.Expenses;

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
            .Include(e => e.Installment)
            .Include(e => e.Refunds)
            .FirstOrDefaultAsync(e => e.Id == id && e.UserId == userId);
    }

    // Each filter is applied only when informed; returns one page plus the total of matching rows
    public async Task<(IReadOnlyList<Expense> Items, int TotalCount)> GetPagedByUserIdAsync(
        Guid userId, TransactionFilter filter, int page, int pageSize)
    {
        var query = _context.Expenses
            .AsNoTracking()
            .Include(e => e.Items)
            .Include(e => e.Installment)
            .Include(e => e.Refunds)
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
            .Include(e => e.Installment)
            .Include(e => e.Refunds)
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

    // Grouped in the database: regular expenses by their own category, mixed purchases by the category
    // of each item (the items add up to the expense, so the account totals stay right)
    public async Task<IReadOnlyList<SummaryRow>> GetTotalsAsync(Guid userId, MonthScope scope)
    {
        var regular = await _context.Expenses
            .AsNoTracking()
            .Where(e => e.UserId == userId && !e.Items.Any())
            .InScope(scope, e => e.AccountId, e => e.Date)
            .GroupBy(e => new { e.AccountId, e.CategoryId })
            .Select(g => new SummaryRow(g.Key.AccountId, g.Key.CategoryId, g.Sum(e => e.Amount), g.Count()))
            .ToListAsync();

        var items = await _context.ExpenseItems
            .AsNoTracking()
            .Where(i => i.Expense.UserId == userId)
            .InScope(scope, i => i.Expense.AccountId, i => i.Expense.Date)
            .GroupBy(i => new { i.Expense.AccountId, i.CategoryId })
            .Select(g => new SummaryRow(g.Key.AccountId, g.Key.CategoryId, g.Sum(i => i.Amount), g.Count()))
            .ToListAsync();

        return [.. regular, .. items];
    }

    public async Task<bool> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync() > 0;
    }
}