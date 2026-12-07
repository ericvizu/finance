using Finance.Data;
using Finance.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Features.Installments;

public class InstallmentRepository : IInstallmentRepository
{
    private readonly AppDbContext _context;

    public InstallmentRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Installment?> GetByIdAsync(Guid id, Guid userId)
    {
        return await _context.Installments
            .Include(i => i.Account)
            .Include(i => i.Category)
            .Include(i => i.Expenses)
            .FirstOrDefaultAsync(i => i.Id == id && i.UserId == userId);
    }

    public async Task<IReadOnlyList<Installment>> GetAllByUserIdAsync(Guid userId)
    {
        return await _context.Installments
            .AsNoTracking()
            .Include(i => i.Account)
            .Include(i => i.Category)
            .Include(i => i.Expenses)
            .Where(i => i.UserId == userId)
            .ToListAsync();
    }

    public void Add(Installment installment)
    {
        _context.Installments.Add(installment);
    }

    public void Remove(Installment installment)
    {
        _context.Installments.Remove(installment);
    }

    public void RemoveExpenses(IEnumerable<Expense> expenses)
    {
        _context.Expenses.RemoveRange(expenses);
    }

    public async Task<bool> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync() > 0;
    }
}
