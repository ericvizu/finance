using Finance.Data;
using Finance.Entities;
using Finance.Features.Invoices;
using Finance.Features.Summary;
using Finance.Shared;
using Microsoft.EntityFrameworkCore;

namespace Finance.Features.Incomes;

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

    public async Task<Income?> GetRefundByIdAsync(Guid id, Guid userId)
    {
        return await _context.Incomes
            .Include(i => i.RefundOfExpense!)
            .ThenInclude(e => e.Refunds)
            .FirstOrDefaultAsync(i => i.Id == id && i.UserId == userId && i.RefundOfExpenseId != null);
    }

    // Each filter is applied only when informed; returns one page plus the total of matching rows
    public async Task<(IReadOnlyList<Income> Items, int TotalCount)> GetPagedByUserIdAsync(
        Guid userId, TransactionFilter filter, int page, int pageSize)
    {
        var query = _context.Incomes
            .AsNoTracking()
            .Where(i => i.UserId == userId);

        if (filter.From.HasValue)
            query = query.Where(i => i.Date >= filter.From.Value);
        if (filter.To.HasValue)
            query = query.Where(i => i.Date <= filter.To.Value);
        if (filter.AccountId.HasValue)
            query = query.Where(i => i.AccountId == filter.AccountId.Value);
        if (filter.CategoryId.HasValue)
            query = query.Where(i => i.CategoryId == filter.CategoryId.Value);

        var totalCount = await query.CountAsync();

        // Stable order (date, then creation, then id) so items don't jump between pages
        var items = await query
            .OrderByDescending(i => i.Date)
            .ThenByDescending(i => i.CreatedAt)
            .ThenBy(i => i.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task<IEnumerable<Income>> GetByAccountIdAsync(Guid accountId, Guid userId)
    {
        return await _context.Incomes
            .AsNoTracking()
            .Where(i => i.UserId == userId && i.AccountId == accountId)
            .OrderByDescending(i => i.Date)
            .ToListAsync();
    }

    public async Task<bool> IsGeneratedByPayslipAsync(Guid incomeId)
    {
        return await _context.Payslips.AnyAsync(p => p.IncomeId == incomeId);
    }

    public void Add(Income income)
    {
        _context.Incomes.Add(income);
    }

    public void Remove(Income income)
    {
        _context.Incomes.Remove(income);
    }

    public async Task<IReadOnlyList<SummaryRow>> GetTotalsAsync(Guid userId, MonthScope scope)
    {
        return await _context.Incomes
            .AsNoTracking()
            .Where(i => i.UserId == userId && i.RefundOfExpenseId == null)
            .InScope(scope, i => i.AccountId, i => i.Date)
            .GroupBy(i => new { i.AccountId, i.CategoryId })
            .Select(g => new SummaryRow(g.Key.AccountId, g.Key.CategoryId, g.Sum(i => i.Amount), g.Count()))
            .ToListAsync();
    }

    public async Task<IReadOnlyList<RefundRow>> GetRefundsAsync(Guid userId, MonthScope scope)
    {
        return await _context.Incomes
            .AsNoTracking()
            .Where(i => i.UserId == userId && i.RefundOfExpenseId != null)
            .InScope(scope, i => i.AccountId, i => i.Date)
            .Select(i => new RefundRow(
                i.AccountId,
                i.Amount,
                i.RefundOfExpense!.Amount,
                i.RefundOfExpense.CategoryId,
                i.RefundOfExpense.Items
                    .OrderBy(item => item.Id)
                    .Select(item => new RefundItemRow(item.CategoryId, item.Amount))
                    .ToList()))
            .ToListAsync();
    }

    public async Task<bool> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync() > 0;
    }
}
