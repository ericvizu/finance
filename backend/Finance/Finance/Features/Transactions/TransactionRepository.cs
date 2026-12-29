using Finance.Data;
using Finance.Enums;
using Finance.Features.Invoices;
using Microsoft.EntityFrameworkCore;

namespace Finance.Features.Transactions;

// Expenses, incomes and transfers read together as one list (UNION ALL in the database), so filters,
// order and pagination work across all of them
public class TransactionRepository : ITransactionRepository
{
    private readonly AppDbContext _context;
    

    public TransactionRepository(AppDbContext context)
    {
        _context = context;
    }

    
    public async Task<(IReadOnlyList<TransactionResponse> Items, int TotalCount)> GetPagedByUserIdAsync(
        Guid userId, TransactionListFilter filter, MonthScope? scope, int page, int pageSize)
    {
        var query = Filtered(userId, filter, scope);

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
                t.Amount, t.Description, t.Date, t.CreatedAt, t.ItemCount, t.ToAccountId, t.ToAccountName,
                t.InstallmentId, t.InstallmentNumber, t.InstallmentCount, t.RefundOfExpenseId, t.RefundedAmount,
                t.TagId, t.TagName, t.Quantity))
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task<TransactionTotalResponse> GetTotalByUserIdAsync(Guid userId, TransactionListFilter filter, MonthScope? scope)
    {
        var account = filter.AccountId;
        var groups = await Filtered(userId, filter, scope)
            .GroupBy(t => new { t.Type, Leaving = account.HasValue && t.AccountId == account.Value })
            .Select(g => new { g.Key.Type, g.Key.Leaving, Sum = g.Sum(t => t.FilteredAmount), Count = g.Count() })
            .ToListAsync();

        decimal Sum(TransactionType type, bool? leaving = null) =>
            groups.Where(g => g.Type == type && (leaving is null || g.Leaving == leaving)).Sum(g => g.Sum);

        var income = Sum(TransactionType.Income);
        var expense = Sum(TransactionType.Expense);
        var transfersIn = account.HasValue ? Sum(TransactionType.Transfer, false) : 0;
        var transfersOut = account.HasValue ? Sum(TransactionType.Transfer, true) : 0;
        return new TransactionTotalResponse(
            income, expense, transfersIn, transfersOut, income - expense + transfersIn - transfersOut, groups.Sum(g => g.Count));
    }

    // The rows of the list with the period and account filters (the account matches either side of a transfer)
    private IQueryable<TransactionRow> Filtered(Guid userId, TransactionListFilter filter, MonthScope? scope)
    {
        var tagIds = filter.TagIds is { Count: > 0 } ? filter.TagIds : null;
        var query = Rows(userId, filter.Type, filter.CategoryId, filter.SearchPattern(), tagIds);

        if (filter.From.HasValue)
            query = query.Where(t => t.Date >= filter.From.Value);
        if (filter.To.HasValue)
            query = query.Where(t => t.Date <= filter.To.Value);
        if (filter.AccountId.HasValue)
            query = query.Where(t => t.AccountId == filter.AccountId.Value || t.ToAccountId == filter.AccountId.Value);
        if (scope is not null)
            query = query.InScope(scope, t => t.AccountId, t => t.Date);

        return query;
    }

    // All kinds in the same shape; only the kind asked for when a type is informed.
    // The category filter goes on each side (before the union): a group also brings its subcategories,
    // and an expense matches when one of its items is in the category. Transfers have no category,
    // so filtering by one leaves them out. The search (an ILIKE pattern) looks at the description without
    // accents, and on an expense also at the descriptions of its items
    private IQueryable<TransactionRow> Rows(
        Guid userId, TransactionType? type, Guid? categoryId, string? search, List<Guid>? tagIds)
    {
        var expenseQuery = _context.Expenses
            .AsNoTracking()
            .Where(e => e.UserId == userId);
        var incomeQuery = _context.Incomes
            .AsNoTracking()
            .Where(i => i.UserId == userId);

        if (categoryId.HasValue)
        {
            var id = categoryId.Value;
            expenseQuery = expenseQuery.Where(e =>
                e.CategoryId == id || e.Category!.ParentId == id
                || e.Items.Any(item => item.CategoryId == id || item.Category!.ParentId == id));
            incomeQuery = incomeQuery.Where(i => i.CategoryId == id || i.Category!.ParentId == id);
        }

        var transferQuery = _context.Transfers
            .AsNoTracking()
            .Where(t => t.UserId == userId && !categoryId.HasValue && tagIds == null);

        if (tagIds is not null)
        {
            expenseQuery = expenseQuery.Where(e =>
                (e.TagId != null && tagIds.Contains(e.TagId.Value))
                || e.Items.Any(item => item.TagId != null && tagIds.Contains(item.TagId.Value)));
            incomeQuery = incomeQuery.Where(_ => false);
        }

        if (search is not null)
        {
            expenseQuery = expenseQuery.Where(e =>
                EF.Functions.ILike(EF.Functions.Unaccent(e.Description), EF.Functions.Unaccent(search), "\\")
                || e.Items.Any(item =>
                    EF.Functions.ILike(EF.Functions.Unaccent(item.Description ?? ""), EF.Functions.Unaccent(search), "\\")));
            incomeQuery = incomeQuery.Where(i =>
                EF.Functions.ILike(EF.Functions.Unaccent(i.Description), EF.Functions.Unaccent(search), "\\"));
            transferQuery = transferQuery.Where(t =>
                EF.Functions.ILike(EF.Functions.Unaccent(t.Description), EF.Functions.Unaccent(search), "\\"));
        }

        var expenses = expenseQuery
            .Select(e => new TransactionRow
            {
                Id = e.Id,
                Type = TransactionType.Expense,
                AccountId = e.AccountId,
                AccountName = e.Account.Name,
                CategoryId = e.CategoryId,
                CategoryName = e.Category != null ? e.Category.Name : null,
                Amount = e.Amount,
                Description = e.Description,
                Date = e.Date,
                CreatedAt = e.CreatedAt,
                ItemCount = e.Items.Count(),
                ToAccountId = null,
                ToAccountName = null,
                InstallmentId = e.InstallmentId,
                InstallmentNumber = e.InstallmentNumber,
                InstallmentCount = e.Installment != null ? e.Installment.Count : null,
                RefundOfExpenseId = null,
                RefundedAmount = e.Refunds.Sum(r => r.Amount),
                TagId = e.TagId,
                TagName = e.Tag != null ? e.Tag.Name : null,
                Quantity = e.Quantity,
                // What counts in the total: the whole expense, or only the items found by the tags and the search
                // (Mercado 15,00 = Coca 5,00 + arroz 10,00: "coca" or the tag Coca count 5,00). A search that
                // finds the purchase's own description leaves every item in
                FilteredAmount = (search == null && tagIds == null) || !e.Items.Any()
                    ? e.Amount
                    : e.Items
                        .Where(item => tagIds == null || (item.TagId != null && tagIds.Contains(item.TagId.Value)))
                        .Where(item => search == null
                            || EF.Functions.ILike(EF.Functions.Unaccent(e.Description), EF.Functions.Unaccent(search), "\\")
                            || EF.Functions.ILike(
                                EF.Functions.Unaccent(item.Description ?? ""), EF.Functions.Unaccent(search), "\\"))
                        .Sum(item => item.Amount)
            });

        var incomes = incomeQuery
            .Select(i => new TransactionRow
            {
                Id = i.Id,
                Type = TransactionType.Income,
                AccountId = i.AccountId,
                AccountName = i.Account.Name,
                CategoryId = i.CategoryId,
                CategoryName = i.Category != null ? i.Category.Name : null,
                Amount = i.Amount,
                Description = i.Description,
                Date = i.Date,
                CreatedAt = i.CreatedAt,
                ItemCount = 0,
                ToAccountId = null,
                ToAccountName = null,
                InstallmentId = null,
                InstallmentNumber = null,
                InstallmentCount = null,
                RefundOfExpenseId = i.RefundOfExpenseId,
                RefundedAmount = 0m,
                TagId = null,
                TagName = null,
                Quantity = 1,
                FilteredAmount = i.Amount
            });

        var transfers = transferQuery
            .Select(t => new TransactionRow
            {
                Id = t.Id,
                Type = TransactionType.Transfer,
                AccountId = t.FromAccountId,
                AccountName = t.FromAccount.Name,
                CategoryId = null,
                CategoryName = null,
                Amount = t.Amount,
                Description = t.Description,
                Date = t.Date,
                CreatedAt = t.CreatedAt,
                ItemCount = 0,
                ToAccountId = t.ToAccountId,
                ToAccountName = t.ToAccount.Name,
                InstallmentId = null,
                InstallmentNumber = null,
                InstallmentCount = null,
                RefundOfExpenseId = null,
                RefundedAmount = 0m,
                TagId = null,
                TagName = null,
                Quantity = 1,
                FilteredAmount = t.Amount
            });

        return type switch
        {
            TransactionType.Expense => expenses,
            TransactionType.Income => incomes,
            TransactionType.Transfer => transfers,
            _ => expenses.Concat(incomes).Concat(transfers)
        };
    }

    // Shape shared by both sides of the union
    private sealed class TransactionRow
    {
        public Guid Id { get; init; }
        public TransactionType Type { get; init; }
        public Guid AccountId { get; init; }
        public string AccountName { get; init; } = string.Empty;
        public Guid? CategoryId { get; init; }
        public string? CategoryName { get; init; }
        public decimal Amount { get; init; }
        public string Description { get; init; } = string.Empty;
        public DateOnly Date { get; init; }
        public DateTime CreatedAt { get; init; }
        public int ItemCount { get; init; }
        public Guid? ToAccountId { get; init; }
        public string? ToAccountName { get; init; }
        public Guid? InstallmentId { get; init; }
        public int? InstallmentNumber { get; init; }
        public int? InstallmentCount { get; init; }
        public Guid? RefundOfExpenseId { get; init; }
        public decimal RefundedAmount { get; init; }
        public Guid? TagId { get; init; }
        public string? TagName { get; init; }
        public int Quantity { get; init; }
        public decimal FilteredAmount { get; init; }
    }
}
