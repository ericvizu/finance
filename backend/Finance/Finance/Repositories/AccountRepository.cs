using Finance.Data;
using Finance.Entities;
using Finance.Enums;
using Finance.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Finance.Repositories;

public class AccountRepository : IAccountRepository
{
    private readonly AppDbContext _context;

    public AccountRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Account?> GetByIdAsync(Guid id, Guid userId)
    {
        return await _context.Accounts.FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId);
    }

    // Optionally filtered by type, newest first
    public async Task<IEnumerable<Account>> GetAllByUserIdAsync(Guid userId, AccountType? type = null)
    {
        var query = _context.Accounts
            .AsNoTracking()
            .Where(a => a.UserId == userId);

        if (type.HasValue)
        {
            query = query.Where(a => a.Type == type.Value);
        }

        return await query
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();
    }

    public void Add(Account account)
    {
        _context.Accounts.Add(account);
    }

    public async Task<bool> ExistsByNameAsync(string name, Guid userId)
    {
        return await _context.Accounts.AnyAsync(a => a.UserId == userId && a.Name == name);
    }

    // True when the account has any expense or income linked to it, or a recurring income that would generate one
    public async Task<bool> HasTransactionsAsync(Guid accountId)
    {
        return await _context.Expenses.AnyAsync(e => e.AccountId == accountId)
            || await _context.Incomes.AnyAsync(i => i.AccountId == accountId)
            || await _context.RecurringIncomes.AnyAsync(r => r.AccountId == accountId);
    }

    // Sums are calculated by the database (empty sets return 0)
    public async Task<decimal> GetTotalIncomeAsync(Guid accountId)
    {
        return await _context.Incomes
            .Where(i => i.AccountId == accountId)
            .SumAsync(i => i.Amount);
    }

    public async Task<decimal> GetTotalExpenseAsync(Guid accountId)
    {
        return await _context.Expenses
            .Where(e => e.AccountId == accountId)
            .SumAsync(e => e.Amount);
    }

    public void Remove(Account account)
    {
        _context.Accounts.Remove(account);
    }

    public async Task<bool> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync() > 0;
    }
}