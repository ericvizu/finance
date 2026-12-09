using Finance.Data;
using Finance.Entities;
using Finance.Enums;
using Microsoft.EntityFrameworkCore;

namespace Finance.Features.Categories;

public class CategoryRepository : ICategoryRepository
{
    private readonly AppDbContext _context;

    public CategoryRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Category?> GetByIdAsync(Guid id, Guid userId)
    {
        return await _context.Categories
            .Include(c => c.Aliases)
            .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);
    }

    // Optionally filtered by type, ordered by name for display
    public async Task<IEnumerable<Category>> GetAllByUserIdAsync(Guid userId, CategoryType? type = null)
    {
        var query = _context.Categories
            .AsNoTracking()
            .Include(c => c.Aliases)
            .Where(c => c.UserId == userId);

        if (type.HasValue)
        {
            query = query.Where(c => c.Type == type.Value);
        }

        return await query
            .OrderBy(c => c.Name)
            .ToListAsync();
    }

    public async Task<bool> ExistsByNameAsync(string name, CategoryType type, Guid userId)
    {
        return await _context.Categories.AnyAsync(c => c.UserId == userId && c.Type == type && c.Name == name);
    }

    // Which of these aliases already belong to another category of the user (with the category, for the error message)
    public async Task<IReadOnlyList<CategoryAlias>> GetAliasesInUseAsync(IEnumerable<string> aliases, Guid userId, Guid? exceptCategoryId = null)
    {
        var list = aliases.ToList();
        return await _context.CategoryAliases
            .AsNoTracking()
            .Include(a => a.Category)
            .Where(a => a.UserId == userId && list.Contains(a.Alias))
            .Where(a => exceptCategoryId == null || a.CategoryId != exceptCategoryId)
            .OrderBy(a => a.Alias)
            .ToListAsync();
    }

    public async Task<Tag?> FindTagByNameAsync(IReadOnlyList<string> names, Guid userId)
    {
        return await _context.Tags
            .AsNoTracking()
            .Where(t => t.UserId == userId
                && (names.Contains(t.Name.ToLower()) || t.Aliases.Any(a => names.Contains(a.Alias))))
            .FirstOrDefaultAsync();
    }

    // True when the category is a group with at least one subcategory
    public async Task<bool> HasChildrenAsync(Guid categoryId)
    {
        return await _context.Categories.AnyAsync(c => c.ParentId == categoryId);
    }

    public void Add(Category category)
    {
        _context.Categories.Add(category);
    }

    public void Remove(Category category)
    {
        _context.Categories.Remove(category);
    }

    public async Task<bool> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync() > 0;
    }
}
