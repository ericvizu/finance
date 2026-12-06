using Finance.Data;
using Finance.DTOs.Transaction;
using Finance.Enums;
using Finance.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Finance.Repositories;

// Expenses and incomes read together as one list (UNION ALL in the database), so filters,
// order and pagination work across both
public class TransactionRepository : ITransactionRepository
{
    private readonly AppDbContext _context;

    public TransactionRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<(IReadOnlyList<TransactionResponse> Items, int TotalCount)> GetPagedByUserIdAsync(
        Guid userId, TransactionListFilter filter, int page, int pageSize)
    {
        var query = Rows(userId, filter.Type);

        if (filter.From.HasValue)
            query = query.Where(t => t.Date >= filter.From.Value);
        if (filter.To.HasValue)
            query = query.Where(t => t.Date <= filter.To.Value);
        if (filter.AccountId.HasValue)
            query = query.Where(t => t.AccountId == filter.AccountId.Value);
        // A group also brings the transactions of its subcategories
        if (filter.CategoryId.HasValue)
            query = query.Where(t => t.CategoryId == filter.CategoryId.Value || t.CategoryParentId == filter.CategoryId.Value);

        var totalCount = await query.CountAsync();

        // Stable order (date, then creation, then id) so items don't jump between pages
        var items = await query
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.CreatedAt)
            .ThenBy(t => t.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new TransactionResponse(
                t.Id, t.Type, t.AccountId, t.AccountName, t.CategoryId, t.CategoryName,
                t.Amount, t.Description, t.Date, t.CreatedAt))
            .ToListAsync();

        return (items, totalCount);
    }

    // Both kinds in the same shape; only the kind asked for when a type is informed
    private IQueryable<TransactionRow> Rows(Guid userId, TransactionType? type)
    {
        var expenses = _context.Expenses
            .AsNoTracking()
            .Where(e => e.UserId == userId)
            .Select(e => new TransactionRow
            {
                Id = e.Id,
                Type = TransactionType.Expense,
                AccountId = e.AccountId,
                AccountName = e.Account.Name,
                CategoryId = e.CategoryId,
                CategoryName = e.Category != null ? e.Category.Name : null,
                CategoryParentId = e.Category != null ? e.Category.ParentId : null,
                Amount = e.Amount,
                Description = e.Description,
                Date = e.Date,
                CreatedAt = e.CreatedAt
            });

        var incomes = _context.Incomes
            .AsNoTracking()
            .Where(i => i.UserId == userId)
            .Select(i => new TransactionRow
            {
                Id = i.Id,
                Type = TransactionType.Income,
                AccountId = i.AccountId,
                AccountName = i.Account.Name,
                CategoryId = i.CategoryId,
                CategoryName = i.Category != null ? i.Category.Name : null,
                CategoryParentId = i.Category != null ? i.Category.ParentId : null,
                Amount = i.Amount,
                Description = i.Description,
                Date = i.Date,
                CreatedAt = i.CreatedAt
            });

        return type switch
        {
            TransactionType.Expense => expenses,
            TransactionType.Income => incomes,
            _ => expenses.Concat(incomes)
        };
    }

    // Shape shared by both sides of the union (with the category's group, used by the category filter)
    private sealed class TransactionRow
    {
        public Guid Id { get; init; }
        public TransactionType Type { get; init; }
        public Guid AccountId { get; init; }
        public string AccountName { get; init; } = string.Empty;
        public Guid? CategoryId { get; init; }
        public string? CategoryName { get; init; }
        public Guid? CategoryParentId { get; init; }
        public decimal Amount { get; init; }
        public string Description { get; init; } = string.Empty;
        public DateOnly Date { get; init; }
        public DateTime CreatedAt { get; init; }
    }
}
