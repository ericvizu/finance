using Finance.Data;
using Finance.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Features.Shortcuts;

public class ShortcutRepository : IShortcutRepository
{
    private readonly AppDbContext _context;

    public ShortcutRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Shortcut?> GetByIdAsync(Guid id, Guid userId)
    {
        return await _context.Shortcuts.FirstOrDefaultAsync(s => s.Id == id && s.UserId == userId);
    }

    public async Task<IReadOnlyList<Shortcut>> GetAllByUserIdAsync(Guid userId, bool tracking = false)
    {
        var query = _context.Shortcuts.Where(s => s.UserId == userId);
        if (!tracking)
        {
            query = query.AsNoTracking();
        }

        return await query.OrderBy(s => s.Position).ThenBy(s => s.Name).ToListAsync();
    }

    public async Task<bool> ExistsByNameAsync(string name, Guid userId, Guid? exceptId = null)
    {
        var lower = name.ToLower();
        return await _context.Shortcuts.AnyAsync(s => s.UserId == userId && s.Id != exceptId && s.Name.ToLower() == lower);
    }

    public void Add(Shortcut shortcut) => _context.Shortcuts.Add(shortcut);

    public void Remove(Shortcut shortcut) => _context.Shortcuts.Remove(shortcut);

    public async Task<bool> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync() > 0;
    }
}
