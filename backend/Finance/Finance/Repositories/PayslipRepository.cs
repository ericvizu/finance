using Finance.Data;
using Finance.Entities;
using Finance.Enums;
using Finance.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Finance.Repositories;

public class PayslipRepository : IPayslipRepository
{
    private readonly AppDbContext _context;

    public PayslipRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Payslip?> GetByIdAsync(Guid id, Guid userId)
    {
        return await _context.Payslips
            .Include(p => p.Salary)
            .Include(p => p.Items)
            .FirstOrDefaultAsync(p => p.Id == id && p.UserId == userId);
    }

    // Most recent month first
    public async Task<IReadOnlyList<Payslip>> GetAllByUserIdAsync(Guid userId, int? year, Guid? salaryId)
    {
        var query = _context.Payslips
            .AsNoTracking()
            .Include(p => p.Salary)
            .Include(p => p.Items)
            .Where(p => p.UserId == userId);

        if (year.HasValue)
            query = query.Where(p => p.Year == year.Value);
        if (salaryId.HasValue)
            query = query.Where(p => p.SalaryId == salaryId.Value);

        return await query
            .OrderByDescending(p => p.Year)
            .ThenByDescending(p => p.Month)
            .ThenBy(p => p.Salary.Name)
            .ToListAsync();
    }

    public async Task<bool> ExistsForMonthAsync(Guid salaryId, int year, int month, Guid? exceptId = null)
    {
        return await _context.Payslips.AnyAsync(p =>
            p.SalaryId == salaryId && p.Year == year && p.Month == month && p.Id != exceptId);
    }

    public async Task<Payslip?> GetPreviousAsync(Guid salaryId, int year, int month, Guid userId)
    {
        var index = year * 12 + month;
        return await _context.Payslips
            .AsNoTracking()
            .Include(p => p.Items)
            .Where(p => p.UserId == userId && p.SalaryId == salaryId && p.Year * 12 + p.Month < index)
            .OrderByDescending(p => p.Year)
            .ThenByDescending(p => p.Month)
            .FirstOrDefaultAsync();
    }

    public async Task<PayslipItem?> GetItemByIdAsync(Guid itemId, Guid userId)
    {
        return await _context.PayslipItems
            .AsNoTracking()
            .Include(i => i.Payslip)
            .FirstOrDefaultAsync(i => i.Id == itemId && i.Payslip.UserId == userId);
    }

    public async Task<IReadOnlyDictionary<Guid, decimal>> GetRepaidAmountsAsync(
        IReadOnlyCollection<Guid> advanceIds, IReadOnlyCollection<Guid>? exceptIds = null)
    {
        if (advanceIds.Count == 0)
            return new Dictionary<Guid, decimal>();

        var except = exceptIds ?? [];
        return await _context.PayslipItems
            .AsNoTracking()
            .Where(i => i.AdvanceId != null && advanceIds.Contains(i.AdvanceId.Value) && !except.Contains(i.Id))
            .GroupBy(i => i.AdvanceId!.Value)
            .Select(g => new { AdvanceId = g.Key, Total = g.Sum(i => i.Amount) })
            .ToDictionaryAsync(g => g.AdvanceId, g => g.Total);
    }

    public async Task<IReadOnlyList<PayslipItem>> GetOpenAdvancesAsync(Guid userId, int year, int month)
    {
        var index = year * 12 + month;
        return await _context.PayslipItems
            .AsNoTracking()
            .Include(i => i.Payslip)
            .Include(i => i.Repayments)
            .Where(i => i.Type == PayslipItemType.Advance
                && i.Payslip.UserId == userId
                && i.Payslip.Year * 12 + i.Payslip.Month < index
                && i.Repayments.Sum(r => r.Amount) < i.Amount)
            .OrderBy(i => i.Payslip.Year)
            .ThenBy(i => i.Payslip.Month)
            .ThenBy(i => i.Id)
            .ToListAsync();
    }

    public async Task<bool> HasRepaymentsAsync(IReadOnlyCollection<Guid> advanceIds)
    {
        if (advanceIds.Count == 0)
            return false;

        return await _context.PayslipItems
            .AnyAsync(i => i.AdvanceId != null && advanceIds.Contains(i.AdvanceId.Value));
    }

    public void Add(Payslip payslip)
    {
        _context.Payslips.Add(payslip);
    }

    public void AddItems(IEnumerable<PayslipItem> items)
    {
        // Lines with ids set by hand on a tracked payslip must be marked as Added (see ExpenseRepository)
        _context.PayslipItems.AddRange(items);
    }

    public void Remove(Payslip payslip)
    {
        _context.Payslips.Remove(payslip);
    }

    public async Task<bool> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync() > 0;
    }
}
