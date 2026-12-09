namespace Finance.Features.Tags;

public interface ITagService
{
    Task<TagResponse> CreateAsync(SaveTagRequest request, Guid userId);
    Task<IReadOnlyList<TagResponse>> GetAllByUserIdAsync(Guid userId);
    Task<TagResponse?> GetByIdAsync(Guid id, Guid userId);
    Task<TagResponse?> UpdateByIdAsync(Guid id, SaveTagRequest request, Guid userId);
    Task<bool> DeleteByIdAsync(Guid id, Guid userId);
    Task<IReadOnlyList<TagTotalResponse>> GetTotalsAsync(Guid userId, DateOnly from, DateOnly to);
    Task<TagResponse> ConvertCategoryAsync(Guid categoryId, ConvertCategoryToTagRequest request, Guid userId);
}
