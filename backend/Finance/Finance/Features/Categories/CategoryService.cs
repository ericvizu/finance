using Finance.Entities;
using Finance.Enums;
using Finance.Shared;

namespace Finance.Features.Categories;

public class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _repository;

    public CategoryService(ICategoryRepository repository)
    {
        _repository = repository;
    }

    public async Task<CategoryResponse> CreateAsync(CreateCategoryRequest request, Guid userId)
    {
        // [Required] guarantees Type is set at this point
        var type = request.Type!.Value;

        if (await _repository.ExistsByNameAsync(request.Name, type, userId))
        {
            throw new ConflictException("Category with this name and type already exists.");
        }

        await EnsureNotATagAsync([AliasNormalizer.Normalize(request.Name)], userId);
        await ValidateParentAsync(request.ParentId, type, userId);
        var aliases = await PrepareAliasesAsync(request.Aliases ?? [], userId);

        var category = new Category
        {
            UserId = userId,
            Name = request.Name,
            Type = type,
            ParentId = request.ParentId,
            Color = request.Color?.ToLowerInvariant(),
            Aliases = aliases.Select(alias => new CategoryAlias { UserId = userId, Alias = alias }).ToList()
        };

        _repository.Add(category);
        await _repository.SaveChangesAsync();
        return MapToResponse(category);
    }

    public async Task<IEnumerable<CategoryResponse>> GetAllByUserIdAsync(Guid userId, CategoryType? type = null)
    {
        var categories = await _repository.GetAllByUserIdAsync(userId, type);
        return categories.Select(MapToResponse);
    }

    public async Task<CategoryResponse?> GetByIdAsync(Guid id, Guid userId)
    {
        var category = await _repository.GetByIdAsync(id, userId);
        return category == null ? null : MapToResponse(category);
    }

    public async Task<CategoryResponse?> UpdateByIdAsync(Guid id, UpdateCategoryRequest request, Guid userId)
    {
        var category = await _repository.GetByIdAsync(id, userId);
        if (category == null)
        {
            return null;
        }

        // The name must stay unique among the user's categories of the same type
        if (category.Name != request.Name && await _repository.ExistsByNameAsync(request.Name, category.Type, userId))
        {
            throw new ConflictException("Category with this name and type already exists.");
        }

        if (category.Name != request.Name)
        {
            await EnsureNotATagAsync([AliasNormalizer.Normalize(request.Name)], userId);
        }

        if (request.ParentId != category.ParentId)
        {
            await ValidateParentAsync(request.ParentId, category.Type, userId, category);
        }

        if (request.Aliases != null)
        {
            await ReplaceAliasesAsync(category, request.Aliases, userId);
        }

        category.Name = request.Name;
        category.ParentId = request.ParentId;
        category.Color = request.Color?.ToLowerInvariant();
        category.UpdatedAt = DateTime.UtcNow;

        await _repository.SaveChangesAsync();
        return MapToResponse(category);
    }

    public async Task<bool> DeleteByIdAsync(Guid id, Guid userId)
    {
        var category = await _repository.GetByIdAsync(id, userId);
        if (category == null)
        {
            return false;
        }

        // Deleting a group would leave its subcategories pointing to nothing
        if (await _repository.HasChildrenAsync(id))
        {
            throw new ConflictException("Category has subcategories; move or delete them first.");
        }

        _repository.Remove(category);
        await _repository.SaveChangesAsync();
        return true;
    }

    // Groups have one level only: the group must be one of the user's categories, of the same type,
    // not inside another group; and a category that already has subcategories can't go inside a group
    private async Task ValidateParentAsync(Guid? parentId, CategoryType type, Guid userId, Category? category = null)
    {
        if (parentId == null)
        {
            return;
        }

        if (category != null && parentId == category.Id)
        {
            throw new ArgumentException("A category can't be its own group.");
        }

        var parent = await _repository.GetByIdAsync(parentId.Value, userId)
            ?? throw new ArgumentException("Group not found.");

        if (parent.Type != type)
        {
            throw new ArgumentException("The group must have the same type as the category.");
        }

        if (parent.ParentId != null)
        {
            throw new ArgumentException("A subcategory can't be used as a group.");
        }

        if (category != null && await _repository.HasChildrenAsync(category.Id))
        {
            throw new ArgumentException("A category with subcategories can't go inside a group.");
        }
    }

    // Normalizes (lowercase, no surrounding spaces), drops repeated ones and checks that no other
    // category of the user already uses them
    private async Task<List<string>> PrepareAliasesAsync(IEnumerable<string> aliases, Guid userId, Guid? categoryId = null)
    {
        var normalized = aliases.Select(AliasNormalizer.Normalize).Distinct().ToList();
        if (normalized.Count == 0)
        {
            return normalized;
        }

        var inUse = await _repository.GetAliasesInUseAsync(normalized, userId, categoryId);
        if (inUse.Count > 0)
        {
            var first = inUse[0];
            throw new ConflictException($"Alias '{first.Alias}' is already used by category '{first.Category.Name}'.");
        }

        await EnsureNotATagAsync(normalized, userId);
        return normalized;
    }

    // A name or alias of a tag can't also be a category's: the quick entry would not know which one was typed
    private async Task EnsureNotATagAsync(IReadOnlyList<string> names, Guid userId)
    {
        var tag = await _repository.FindTagByNameAsync(names, userId);
        if (tag != null)
        {
            throw new ConflictException($"This name is already used by the tag '{tag.Name}'.");
        }
    }

    // Keeps the aliases that are still wanted, removes the others and adds the new ones
    private async Task ReplaceAliasesAsync(Category category, IEnumerable<string> aliases, Guid userId)
    {
        var wanted = await PrepareAliasesAsync(aliases, userId, category.Id);

        foreach (var removed in category.Aliases.Where(a => !wanted.Contains(a.Alias)).ToList())
        {
            category.Aliases.Remove(removed);
        }

        foreach (var alias in wanted.Where(w => category.Aliases.All(a => a.Alias != w)))
        {
            category.Aliases.Add(new CategoryAlias { UserId = userId, Alias = alias });
        }
    }

    private static CategoryResponse MapToResponse(Category category)
    {
        var aliases = category.Aliases.Select(a => a.Alias).Order().ToList();
        return new CategoryResponse(
            category.Id, category.Name, category.Type, category.ParentId, category.Color, aliases, category.CreatedAt);
    }
}
