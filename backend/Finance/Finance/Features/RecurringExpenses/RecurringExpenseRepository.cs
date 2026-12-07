using Finance.Data;
using Finance.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Finance.Features.RecurringExpenses;

public class RecurringExpenseRepository : IRecurringExpenseRepository
{
    private readonly AppDbContext _context;

    public RecurringExpenseRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<RecurringExpense?> GetByIdAsync(Guid id, Guid userId)
    {
        return await _context.RecurringExpenses
            .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);
    }

    public async Task<IReadOnlyList<RecurringExpense>> GetAllByUserIdAsync(Guid userId)
    {
        return await _context.RecurringExpenses
            .AsNoTracking()
            .Where(r => r.UserId == userId)
            .OrderBy(r => r.DayOfMonth)
            .ThenBy(r => r.Description)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<RecurringExpense>> GetPendingAsync(Guid userId, DateOnly month)
    {
        return await _context.RecurringExpenses
            .Where(r => r.UserId == userId
                && r.StartMonth <= month
                && (r.LastGeneratedMonth == null || r.LastGeneratedMonth < month)
                && (r.EndMonth == null || r.LastGeneratedMonth == null || r.LastGeneratedMonth < r.EndMonth))
            .OrderBy(r => r.CreatedAt)
            .ToListAsync();
    }

    public void Add(RecurringExpense recurringExpense)
    {
        _context.RecurringExpenses.Add(recurringExpense);
    }

    public void Remove(RecurringExpense recurringExpense)
    {
        _context.RecurringExpenses.Remove(recurringExpense);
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
