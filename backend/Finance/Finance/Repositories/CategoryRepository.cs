using Finance.Data;
using Finance.Entities;
using Finance.Enums;
using Finance.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Finance.Repositories;

public class CategoryRepository : ICategoryRepository
{
    private readonly AppDbContext _context;

    public CategoryRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Category?> GetByIdAsync(Guid id, Guid userId)
    {
        return await _context.Categories.FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);
    }

    // Optionally filtered by type, ordered by name for display
    public async Task<IEnumerable<Category>> GetAllByUserIdAsync(Guid userId, CategoryType? type = null)
    {
        var query = _context.Categories
            .AsNoTracking()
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
