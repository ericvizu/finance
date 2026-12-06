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

    public async Task<IEnumerable<Income>> GetAllByUserIdAsync(Guid userId)
    {
        return await _context.Incomes
            .AsNoTracking()
            .Where(i => i.UserId == userId)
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
