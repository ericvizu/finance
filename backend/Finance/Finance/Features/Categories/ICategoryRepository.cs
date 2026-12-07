using Finance.Entities;
using Finance.Enums;

namespace Finance.Features.Categories;

public interface ICategoryRepository
{
    Task<Category?> GetByIdAsync(Guid id, Guid userId);
    Task<IEnumerable<Category>> GetAllByUserIdAsync(Guid userId, CategoryType? type = null);
    Task<bool> ExistsByNameAsync(string name, CategoryType type, Guid userId);
    Task<IReadOnlyList<CategoryAlias>> GetAliasesInUseAsync(IEnumerable<string> aliases, Guid userId, Guid? exceptCategoryId = null);
    Task<bool> HasChildrenAsync(Guid categoryId);
    void Add(Category category);
    void Remove(Category category);

    Task<bool> SaveChangesAsync();
}
