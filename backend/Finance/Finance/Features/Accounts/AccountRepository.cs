using Finance.Data;
using Finance.Entities;
using Finance.Enums;
using Microsoft.EntityFrameworkCore;

namespace Finance.Features.Accounts;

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

    // Optionally filtered by type, newest first. "Fora do app" (External) is never listed
    public async Task<IEnumerable<Account>> GetAllByUserIdAsync(Guid userId, AccountType? type = null)
    {
        var query = _context.Accounts
            .AsNoTracking()
            .Where(a => a.UserId == userId && a.Type != AccountType.External);

        if (type.HasValue)
        {
            query = query.Where(a => a.Type == type.Value);
        }

        return await query
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();
    }

    // The user's "Fora do app" account, if it was already created
    public async Task<Account?> GetExternalAsync(Guid userId)
    {
        return await _context.Accounts.FirstOrDefaultAsync(a => a.UserId == userId && a.Type == AccountType.External);
    }

    public void Add(Account account)
    {
        _context.Accounts.Add(account);
    }

    public async Task<bool> ExistsByNameAsync(string name, Guid userId)
    {
        return await _context.Accounts.AnyAsync(a => a.UserId == userId && a.Name == name);
    }

    // True when the account has any expense, income or transfer linked to it, or a recurring income that would generate one
    public async Task<bool> HasTransactionsAsync(Guid accountId)
    {
        return await _context.Expenses.AnyAsync(e => e.AccountId == accountId)
            || await _context.Incomes.AnyAsync(i => i.AccountId == accountId)
            || await _context.RecurringIncomes.AnyAsync(r => r.AccountId == accountId)
            || await _context.RecurringTransfers.AnyAsync(r => r.FromAccountId == accountId || r.ToAccountId == accountId)
            || await HasTransfersAsync(accountId);
    }

    // On either side: money that left or arrived in the account
    public async Task<bool> HasTransfersAsync(Guid accountId)
    {
        return await _context.Transfers.AnyAsync(t => t.FromAccountId == accountId || t.ToAccountId == accountId);
    }

    // Sums are calculated by the database (empty sets return 0)
    // The totals count only what is dated up to `until` (today: future installments aren't in the balance yet)
    public async Task<decimal> GetTotalIncomeAsync(Guid accountId, DateOnly until)
    {
        return await _context.Incomes
            .Where(i => i.AccountId == accountId && i.Date <= until)
            .SumAsync(i => i.Amount);
    }

    public async Task<decimal> GetTotalExpenseAsync(Guid accountId, DateOnly until)
    {
        return await _context.Expenses
            .Where(e => e.AccountId == accountId && e.Date <= until)
            .SumAsync(e => e.Amount);
    }

    // How the balance changes with what is dated after `after` (installments, future entries): one query
    public async Task<decimal> GetChangeAfterAsync(Guid accountId, DateOnly after)
    {
        return await _context.Accounts
            .Where(a => a.Id == accountId)
            .Select(a =>
                _context.Incomes.Where(i => i.AccountId == accountId && i.Date > after).Sum(i => i.Amount)
                - _context.Expenses.Where(e => e.AccountId == accountId && e.Date > after).Sum(e => e.Amount)
                + _context.Transfers.Where(t => t.ToAccountId == accountId && t.Date > after).Sum(t => t.Amount)
                - _context.Transfers.Where(t => t.FromAccountId == accountId && t.Date > after).Sum(t => t.Amount))
            .FirstOrDefaultAsync();
    }

    // The account is a cofrinho (has a savings goal)
    public async Task<bool> HasSavingsGoalAsync(Guid accountId)
    {
        return await _context.SavingsGoals.AnyAsync(g => g.AccountId == accountId);
    }

    // The account has limit, due day and closing estimate saved
    public async Task<bool> HasCreditCardAsync(Guid accountId)
    {
        return await _context.CreditCards.AnyAsync(c => c.AccountId == accountId);
    }

    public async Task<decimal> GetTotalTransferInAsync(Guid accountId, DateOnly until)
    {
        return await _context.Transfers
            .Where(t => t.ToAccountId == accountId && t.Date <= until)
            .SumAsync(t => t.Amount);
    }

    public async Task<decimal> GetTotalTransferOutAsync(Guid accountId, DateOnly until)
    {
        return await _context.Transfers
            .Where(t => t.FromAccountId == accountId && t.Date <= until)
            .SumAsync(t => t.Amount);
    }

    // One query: the sums are subqueries per person account (empty sets return 0)
    public async Task<IReadOnlyList<PersonLedgerRow>> GetPeopleLedgerAsync(Guid userId, DateOnly from, DateOnly to)
    {
        return await _context.Accounts
            .Where(a => a.UserId == userId && a.Type == AccountType.Person)
            .Select(a => new PersonLedgerRow(
                a.Id,
                -a.InitialBalance
                    + _context.Expenses.Where(e => e.AccountId == a.Id && e.Date < from).Sum(e => e.Amount)
                    - _context.Incomes.Where(i => i.AccountId == a.Id && i.Date < from).Sum(i => i.Amount)
                    - _context.Transfers.Where(t => t.ToAccountId == a.Id && t.Date < from).Sum(t => t.Amount)
                    + _context.Transfers.Where(t => t.FromAccountId == a.Id && t.Date < from).Sum(t => t.Amount),
                _context.Transfers.Where(t => t.ToAccountId == a.Id && t.Date >= from && t.Date <= to).Sum(t => t.Amount),
                _context.Transfers.Where(t => t.FromAccountId == a.Id && t.Date >= from && t.Date <= to).Sum(t => t.Amount)))
            .ToListAsync();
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