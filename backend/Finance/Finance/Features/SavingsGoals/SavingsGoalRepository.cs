using Finance.Data;
using Finance.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Features.SavingsGoals;

public class SavingsGoalRepository : ISavingsGoalRepository
{
    private readonly AppDbContext _context;

    public SavingsGoalRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<SavingsGoal?> GetByAccountIdAsync(Guid accountId, Guid userId)
    {
        return await _context.SavingsGoals
            .FirstOrDefaultAsync(g => g.AccountId == accountId && g.Account.UserId == userId);
    }

    // One query: the sums are subqueries per account (empty sets return 0). The balance counts what is dated up to
    // asOf (today), like the account balance
    public async Task<IReadOnlyList<SavingsGoalRow>> GetRowsAsync(
        Guid userId, DateOnly monthFrom, DateOnly monthTo, DateOnly asOf, Guid? accountId = null)
    {
        return await _context.SavingsGoals
            .Where(g => g.Account.UserId == userId && (accountId == null || g.AccountId == accountId))
            .OrderBy(g => g.Account.Name)
            .Select(g => new SavingsGoalRow(
                g.AccountId,
                g.Account.Name,
                g.TargetAmount,
                g.TargetDate,
                g.CreatedAt,
                g.Account.InitialBalance
                    + _context.Incomes.Where(i => i.AccountId == g.AccountId && i.Date <= asOf).Sum(i => i.Amount)
                    - _context.Expenses.Where(e => e.AccountId == g.AccountId && e.Date <= asOf).Sum(e => e.Amount)
                    + _context.Transfers.Where(t => t.ToAccountId == g.AccountId && t.Date <= asOf).Sum(t => t.Amount)
                    - _context.Transfers.Where(t => t.FromAccountId == g.AccountId && t.Date <= asOf).Sum(t => t.Amount),
                _context.Transfers
                    .Where(t => t.ToAccountId == g.AccountId && t.Date >= monthFrom && t.Date <= monthTo)
                    .Sum(t => t.Amount)
                - _context.Transfers
                    .Where(t => t.FromAccountId == g.AccountId && t.Date >= monthFrom && t.Date <= monthTo)
                    .Sum(t => t.Amount)))
            .ToListAsync();
    }

    public void Add(SavingsGoal goal)
    {
        _context.SavingsGoals.Add(goal);
    }

    public void Remove(SavingsGoal goal)
    {
        _context.SavingsGoals.Remove(goal);
    }

    public async Task<bool> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync() > 0;
    }
}
