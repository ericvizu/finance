using Finance.Entities;
using Finance.Enums;

namespace Finance.Interfaces;

public interface ICategoryRepository
{
    Task<Category?> GetByIdAsync(Guid id, Guid userId);
    Task<IEnumerable<Category>> GetAllByUserIdAsync(Guid userId, CategoryType? type = null);
    Task<bool> ExistsByNameAsync(string name, CategoryType type, Guid userId);
    void Add(Category category);
    void Remove(Category category);

    Task<bool> SaveChangesAsync();
}
