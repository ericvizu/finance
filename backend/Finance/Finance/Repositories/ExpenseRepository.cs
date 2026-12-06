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
        return await _context.Expenses.FirstOrDefaultAsync(e => e.Id == id && e.UserId == userId);
    }

    // Each filter is applied only when informed
    public async Task<IEnumerable<Expense>> GetAllByUserIdAsync(Guid userId, TransactionFilter filter)
    {
        var query = _context.Expenses
            .AsNoTracking()
            .Where(e => e.UserId == userId);

        if (filter.From.HasValue)
            query = query.Where(e => e.Date >= filter.From.Value);
        if (filter.To.HasValue)
            query = query.Where(e => e.Date <= filter.To.Value);
        if (filter.AccountId.HasValue)
            query = query.Where(e => e.AccountId == filter.AccountId.Value);
        if (filter.CategoryId.HasValue)
            query = query.Where(e => e.CategoryId == filter.CategoryId.Value);

        return await query
            .OrderByDescending(e => e.Date)
            .ToListAsync();
    }

    public async Task<IEnumerable<Expense>> GetByAccountIdAsync(Guid accountId, Guid userId)
    {
        return await _context.Expenses
            .AsNoTracking()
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

    public async Task<bool> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync() > 0;
    }
}