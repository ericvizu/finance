using Finance.Entities;

namespace Finance.Features.Tags;

public interface ITagRepository
{
    Task<Tag?> GetByIdAsync(Guid id, Guid userId);
    Task<IReadOnlyList<Tag>> GetAllByUserIdAsync(Guid userId);

    // The first of these names (normalized) already used as a tag name or alias, or a category name or alias;
    // null when all are free. The tag and category given are left out (the one being saved or converted)
    Task<NameConflict?> FindNameInUseAsync(
        IReadOnlyList<string> names, Guid userId, Guid? exceptTagId = null, Guid? exceptCategoryId = null);

    Task<IReadOnlyList<TagTotalResponse>> GetTotalsAsync(Guid userId, DateOnly from, DateOnly to);

    // In one transaction: saves the tag, moves the category's expenses, items, recurring expenses and installments
    // to the target category (expenses and items also get the tag, unless they already have one) and deletes it
    Task ConvertCategoryAsync(Category category, Tag tag, Guid targetCategoryId);

    void Add(Tag tag);
    void Remove(Tag tag);
    Task<bool> SaveChangesAsync();
}
