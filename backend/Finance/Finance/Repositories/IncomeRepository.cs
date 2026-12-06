using Finance.DTOs.Common;
using Finance.Data;
using Finance.Entities;
using Finance.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Finance.Repositories;

public class IncomeRepository : IIncomeRepository
{
    private readonly AppDbContext _context;

    public IncomeRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Income?> GetByIdAsync(Guid id, Guid userId)
    {
        return await _context.Incomes.FirstOrDefaultAsync(i => i.Id == id && i.UserId == userId);
    }

    // Each filter is applied only when informed
    public async Task<IEnumerable<Income>> GetAllByUserIdAsync(Guid userId, TransactionFilter filter)
    {
        var query = _context.Incomes
            .AsNoTracking()
            .Where(i => i.UserId == userId);

        if (filter.From.HasValue)
            query = query.Where(i => i.Date >= filter.From.Value);
        if (filter.To.HasValue)
            query = query.Where(i => i.Date <= filter.To.Value);
        if (filter.AccountId.HasValue)
            query = query.Where(i => i.AccountId == filter.AccountId.Value);
        if (filter.CategoryId.HasValue)
            query = query.Where(i => i.CategoryId == filter.CategoryId.Value);

        return await query
            .OrderByDescending(i => i.Date)
            .ToListAsync();
    }

    public async Task<IEnumerable<Income>> GetByAccountIdAsync(Guid accountId, Guid userId)
    {
        return await _context.Incomes
            .AsNoTracking()
            .Where(i => i.UserId == userId && i.AccountId == accountId)
            .OrderByDescending(i => i.Date)
            .ToListAsync();
    }

    public void Add(Income income)
    {
        _context.Incomes.Add(income);
    }

    public void Remove(Income income)
    {
        _context.Incomes.Remove(income);
    }

    public async Task<bool> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync() > 0;
    }
}
