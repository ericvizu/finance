using Finance.Data;
using Finance.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Features.Tags;

public class TagRepository : ITagRepository
{
    private readonly AppDbContext _context;

    public TagRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Tag?> GetByIdAsync(Guid id, Guid userId)
    {
        return await _context.Tags
            .Include(t => t.Aliases)
            .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);
    }

    public async Task<IReadOnlyList<Tag>> GetAllByUserIdAsync(Guid userId)
    {
        return await _context.Tags
            .AsNoTracking()
            .Include(t => t.Aliases)
            .Where(t => t.UserId == userId)
            .OrderBy(t => t.Name)
            .ToListAsync();
    }

    public async Task<NameConflict?> FindNameInUseAsync(
        IReadOnlyList<string> names, Guid userId, Guid? exceptTagId = null, Guid? exceptCategoryId = null)
    {
        var tag = await _context.Tags.AsNoTracking()
            .Where(t => t.UserId == userId && t.Id != exceptTagId && names.Contains(t.Name.ToLower()))
            .Select(t => t.Name)
            .FirstOrDefaultAsync();
        if (tag != null)
        {
            return new NameConflict($"'{tag.ToLowerInvariant()}' is already the tag '{tag}'.");
        }

        var tagAlias = await _context.TagAliases.AsNoTracking()
            .Where(a => a.UserId == userId && a.TagId != exceptTagId && names.Contains(a.Alias))
            .Select(a => new { a.Alias, a.Tag.Name })
            .FirstOrDefaultAsync();
        if (tagAlias != null)
        {
            return new NameConflict($"'{tagAlias.Alias}' is already an alias of the tag '{tagAlias.Name}'.");
        }

        var category = await _context.Categories.AsNoTracking()
            .Where(c => c.UserId == userId && c.Id != exceptCategoryId && names.Contains(c.Name.ToLower()))
            .Select(c => c.Name)
            .FirstOrDefaultAsync();
        if (category != null)
        {
            return new NameConflict($"'{category.ToLowerInvariant()}' is already the category '{category}'.");
        }

        var categoryAlias = await _context.CategoryAliases.AsNoTracking()
            .Where(a => a.UserId == userId && a.CategoryId != exceptCategoryId && names.Contains(a.Alias))
            .Select(a => new { a.Alias, a.Category.Name })
            .FirstOrDefaultAsync();
        return categoryAlias == null
            ? null
            : new NameConflict($"'{categoryAlias.Alias}' is already an alias of the category '{categoryAlias.Name}'.");
    }

    public async Task<IReadOnlyList<TagTotalResponse>> GetTotalsAsync(Guid userId, DateOnly from, DateOnly to)
    {
        var expenses = await _context.Expenses.AsNoTracking()
            .Where(e => e.UserId == userId && e.TagId != null && e.Date >= from && e.Date <= to)
            .GroupBy(e => e.TagId!.Value)
            .Select(g => new { TagId = g.Key, Amount = g.Sum(e => e.Amount), Count = g.Count(), Units = g.Sum(e => e.Quantity) })
            .ToListAsync();
        var items = await _context.ExpenseItems.AsNoTracking()
            .Where(i => i.TagId != null && i.Expense.UserId == userId && i.Expense.Date >= from && i.Expense.Date <= to)
            .GroupBy(i => i.TagId!.Value)
            .Select(g => new { TagId = g.Key, Amount = g.Sum(i => i.Amount), Count = g.Count(), Units = g.Sum(i => i.Quantity) })
            .ToListAsync();

        return expenses.Concat(items)
            .GroupBy(t => t.TagId)
            .Select(g => new TagTotalResponse(g.Key, g.Sum(t => t.Amount), g.Sum(t => t.Count), g.Sum(t => t.Units)))
            .ToList();
    }

    public async Task ConvertCategoryAsync(Category category, Tag tag, Guid targetCategoryId)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();

        _context.Tags.Add(tag);
        await _context.SaveChangesAsync();

        var sourceId = category.Id;
        Guid? tagId = tag.Id;
        await _context.Expenses
            .Where(e => e.CategoryId == sourceId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(e => e.TagId, e => e.TagId ?? tagId)
                .SetProperty(e => e.CategoryId, targetCategoryId));
        await _context.ExpenseItems
            .Where(i => i.CategoryId == sourceId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(i => i.TagId, i => i.TagId ?? tagId)
                .SetProperty(i => i.CategoryId, targetCategoryId));
        await _context.RecurringExpenses
            .Where(r => r.CategoryId == sourceId)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.CategoryId, targetCategoryId));
        await _context.Installments
            .Where(i => i.CategoryId == sourceId)
            .ExecuteUpdateAsync(s => s.SetProperty(i => i.CategoryId, targetCategoryId));

        // The aliases now belong to the tag; removing the category removes its own copies
        _context.Categories.Remove(category);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public void Add(Tag tag) => _context.Tags.Add(tag);

    public void Remove(Tag tag) => _context.Tags.Remove(tag);

    public async Task<bool> SaveChangesAsync() => await _context.SaveChangesAsync() > 0;
}
