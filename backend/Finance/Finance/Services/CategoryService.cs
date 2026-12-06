using Finance.DTOs.Category;
using Finance.Entities;
using Finance.Enums;
using Finance.Exceptions;
using Finance.Helpers;
using Finance.Interfaces;

namespace Finance.Services;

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

        _repository.Remove(category);
        await _repository.SaveChangesAsync();
        return true;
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

        return normalized;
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
