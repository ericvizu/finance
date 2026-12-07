using Finance.Data;
using Finance.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Features.Transfers;

public class TransferRepository : ITransferRepository
{
    private readonly AppDbContext _context;

    public TransferRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Transfer?> GetByIdAsync(Guid id, Guid userId)
    {
        return await _context.Transfers.FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);
    }

    // Each filter is applied only when informed; returns one page plus the total of matching rows
    public async Task<(IReadOnlyList<Transfer> Items, int TotalCount)> GetPagedByUserIdAsync(
        Guid userId, TransferFilter filter, int page, int pageSize)
    {
        var query = _context.Transfers
            .AsNoTracking()
            .Where(t => t.UserId == userId);

        if (filter.From.HasValue)
            query = query.Where(t => t.Date >= filter.From.Value);
        if (filter.To.HasValue)
            query = query.Where(t => t.Date <= filter.To.Value);
        if (filter.AccountId.HasValue)
            query = query.Where(t => t.FromAccountId == filter.AccountId.Value || t.ToAccountId == filter.AccountId.Value);

        var totalCount = await query.CountAsync();

        // Stable order (date, then creation, then id) so items don't jump between pages
        var items = await query
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.CreatedAt)
            .ThenBy(t => t.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    public void Add(Transfer transfer)
    {
        _context.Transfers.Add(transfer);
    }

    public void Remove(Transfer transfer)
    {
        _context.Transfers.Remove(transfer);
    }

    public async Task<bool> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync() > 0;
    }
}
