using Finance.Entities;

namespace Finance.Features.Shortcuts;

public interface IShortcutRepository
{
    Task<Shortcut?> GetByIdAsync(Guid id, Guid userId);
    // In button order
    Task<IReadOnlyList<Shortcut>> GetAllByUserIdAsync(Guid userId, bool tracking = false);
    Task<bool> ExistsByNameAsync(string name, Guid userId, Guid? exceptId = null);
    void Add(Shortcut shortcut);
    void Remove(Shortcut shortcut);
    Task<bool> SaveChangesAsync();
}
