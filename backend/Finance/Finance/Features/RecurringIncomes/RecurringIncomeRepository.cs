using Finance.Data;
using Finance.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Finance.Features.RecurringIncomes;

public class RecurringIncomeRepository : IRecurringIncomeRepository
{
    private readonly AppDbContext _context;

    public RecurringIncomeRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<RecurringIncome?> GetByIdAsync(Guid id, Guid userId)
    {
        return await _context.RecurringIncomes
            .Include(r => r.Salary)
            .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);
    }

    public async Task<IReadOnlyList<RecurringIncome>> GetAllByUserIdAsync(Guid userId)
    {
        return await _context.RecurringIncomes
            .AsNoTracking()
            .Include(r => r.Salary)
            .Where(r => r.UserId == userId)
            .OrderBy(r => r.DayOfMonth)
            .ThenBy(r => r.Description)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<RecurringIncome>> GetPendingAsync(Guid userId, DateOnly month)
    {
        return await _context.RecurringIncomes
            .Include(r => r.Salary)
            .Where(r => r.UserId == userId
                && r.StartMonth <= month
                && (r.LastGeneratedMonth == null || r.LastGeneratedMonth < month)
                && (r.EndMonth == null || r.LastGeneratedMonth == null || r.LastGeneratedMonth < r.EndMonth))
            .OrderBy(r => r.CreatedAt)
            .ToListAsync();
    }

    public async Task<bool> ExistsForSalaryAsync(Guid salaryId, Guid? exceptId = null)
    {
        return await _context.RecurringIncomes.AnyAsync(r => r.SalaryId == salaryId && r.Id != exceptId);
    }

    public async Task<RecurringIncome?> GetBySalaryIdAsync(Guid salaryId)
    {
        return await _context.RecurringIncomes.FirstOrDefaultAsync(r => r.SalaryId == salaryId);
    }

    public async Task<bool> IsUsedByRecurringTransferAsync(Guid id)
    {
        return await _context.RecurringTransfers.AnyAsync(t => t.RecurringIncomeId == id);
    }

    public void Add(RecurringIncome recurringIncome)
    {
        _context.RecurringIncomes.Add(recurringIncome);
    }

    public void Remove(RecurringIncome recurringIncome)
    {
        _context.RecurringIncomes.Remove(recurringIncome);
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
