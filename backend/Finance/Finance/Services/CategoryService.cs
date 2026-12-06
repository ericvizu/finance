using Finance.DTOs.Category;
using Finance.Entities;
using Finance.Enums;
using Finance.Exceptions;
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

        var category = new Category
        {
            UserId = userId,
            Name = request.Name,
            Type = type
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

        category.Name = request.Name;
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

    private static CategoryResponse MapToResponse(Category category)
    {
        return new CategoryResponse(category.Id, category.Name, category.Type, category.CreatedAt);
    }
}
