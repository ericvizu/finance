using Finance.Enums;

namespace Finance.Features.Categories;

public interface ICategoryService
{
    Task<CategoryResponse> CreateAsync(CreateCategoryRequest request, Guid userId);
    Task<IEnumerable<CategoryResponse>> GetAllByUserIdAsync(Guid userId, CategoryType? type = null);
    Task<CategoryResponse?> GetByIdAsync(Guid id, Guid userId);
    Task<CategoryResponse?> UpdateByIdAsync(Guid id, UpdateCategoryRequest request, Guid userId);
    Task<bool> DeleteByIdAsync(Guid id, Guid userId);
}
