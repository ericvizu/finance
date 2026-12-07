using Finance.Data;
using Finance.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Finance.Features.Invoices;

public class InvoiceRepository : IInvoiceRepository
{
    private readonly AppDbContext _context;

    public InvoiceRepository(AppDbContext context)
    {
        _context = context;
    }

    // Same idea as the recurring income generation, with its own key so the two don't wait for each other
    public async Task<IDbContextTransaction> BeginGenerationAsync(Guid userId)
    {
        var transaction = await _context.Database.BeginTransactionAsync();
        var key = "invoice:" + userId;
        await _context.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))");
        return transaction;
    }

    public async Task<List<Invoice>> GetByAccountIdAsync(Guid accountId)
    {
        return await _context.Invoices
            .Where(i => i.AccountId == accountId)
            .OrderBy(i => i.ClosingDate)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<Invoice>> GetAllByUserIdAsync(Guid userId, Guid? accountId = null)
    {
        var query = _context.Invoices
            .AsNoTracking()
            .Include(i => i.Account)
            .Where(i => i.Account.UserId == userId);

        if (accountId.HasValue)
            query = query.Where(i => i.AccountId == accountId.Value);

        return await query
            .OrderBy(i => i.AccountId)
            .ThenBy(i => i.ClosingDate)
            .ToListAsync();
    }

    public async Task<Invoice?> GetByIdAsync(Guid id, Guid userId)
    {
        return await _context.Invoices
            .Include(i => i.Account)
            .FirstOrDefaultAsync(i => i.Id == id && i.Account.UserId == userId);
    }

    public async Task<(DateOnly? First, DateOnly? Last)> GetMovementRangeAsync(Guid accountId)
    {
        var expenses = _context.Expenses.Where(e => e.AccountId == accountId).Select(e => e.Date);
        var incomes = _context.Incomes.Where(i => i.AccountId == accountId).Select(i => i.Date);
        var dates = expenses.Concat(incomes);
        var first = await dates.Select(d => (DateOnly?)d).MinAsync();
        var last = await dates.Select(d => (DateOnly?)d).MaxAsync();
        return (first, last);
    }

    public async Task<IReadOnlyList<DailyAmount>> GetDailyExpensesAsync(
        IReadOnlyCollection<Guid> accountIds, DateOnly from, DateOnly to)
    {
        return await _context.Expenses
            .AsNoTracking()
            .Where(e => accountIds.Contains(e.AccountId) && e.Date >= from && e.Date < to)
            .GroupBy(e => new { e.AccountId, e.Date })
            .Select(g => new DailyAmount(g.Key.AccountId, g.Key.Date, g.Sum(e => e.Amount), g.Count()))
            .ToListAsync();
    }

    public async Task<IReadOnlyList<DailyAmount>> GetDailyIncomesAsync(
        IReadOnlyCollection<Guid> accountIds, DateOnly from, DateOnly to)
    {
        return await _context.Incomes
            .AsNoTracking()
            .Where(i => accountIds.Contains(i.AccountId) && i.Date >= from && i.Date < to)
            .GroupBy(i => new { i.AccountId, i.Date })
            .Select(g => new DailyAmount(g.Key.AccountId, g.Key.Date, g.Sum(i => i.Amount), g.Count()))
            .ToListAsync();
    }

    public async Task<IReadOnlyDictionary<Guid, decimal>> GetPaidAsync(IReadOnlyCollection<Guid> invoiceIds)
    {
        return await _context.Transfers
            .AsNoTracking()
            .Where(t => t.InvoiceId.HasValue && invoiceIds.Contains(t.InvoiceId.Value))
            .GroupBy(t => t.InvoiceId!.Value)
            .Select(g => new { Id = g.Key, Paid = g.Sum(t => t.Amount) })
            .ToDictionaryAsync(x => x.Id, x => x.Paid);
    }

    public void Add(Invoice invoice)
    {
        _context.Invoices.Add(invoice);
    }

    public async Task<bool> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync() > 0;
    }
}
