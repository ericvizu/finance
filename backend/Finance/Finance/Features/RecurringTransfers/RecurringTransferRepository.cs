using Finance.Data;
using Finance.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Finance.Features.RecurringTransfers;

public class RecurringTransferRepository : IRecurringTransferRepository
{
    private readonly AppDbContext _context;

    public RecurringTransferRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<RecurringTransfer?> GetByIdAsync(Guid id, Guid userId)
    {
        return await _context.RecurringTransfers
            .Include(r => r.RecurringIncome).ThenInclude(i => i!.Salary)
            .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);
    }

    public async Task<IReadOnlyList<RecurringTransfer>> GetAllByUserIdAsync(Guid userId)
    {
        return await _context.RecurringTransfers
            .AsNoTracking()
            .Include(r => r.RecurringIncome).ThenInclude(i => i!.Salary)
            .Where(r => r.UserId == userId)
            .OrderBy(r => r.DayOfMonth)
            .ThenBy(r => r.Description)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<RecurringTransfer>> GetPendingAsync(Guid userId, DateOnly month)
    {
        return await _context.RecurringTransfers
            .Where(r => r.UserId == userId
                && r.StartMonth <= month
                && (r.LastGeneratedMonth == null || r.LastGeneratedMonth < month)
                && (r.EndMonth == null || r.LastGeneratedMonth == null || r.LastGeneratedMonth < r.EndMonth))
            .OrderBy(r => r.CreatedAt)
            .ToListAsync();
    }

    public void Add(RecurringTransfer recurringTransfer)
    {
        _context.RecurringTransfers.Add(recurringTransfer);
    }

    public void Remove(RecurringTransfer recurringTransfer)
    {
        _context.RecurringTransfers.Remove(recurringTransfer);
    }

    public async Task<IDbContextTransaction> BeginGenerationAsync(Guid userId)
    {
        var transaction = await _context.Database.BeginTransactionAsync();
        await _context.Database.ExecuteSqlAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({userId.ToString()}, 0))");
        return transaction;
    }

    public async Task<bool> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync() > 0;
    }
}
