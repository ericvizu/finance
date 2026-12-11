namespace Finance.Features.Shortcuts;

public interface IShortcutService
{
    Task<ShortcutResponse> CreateAsync(SaveShortcutRequest request, Guid userId);
    Task<IReadOnlyList<ShortcutResponse>> GetAllByUserIdAsync(Guid userId);
    Task<ShortcutResponse?> GetByIdAsync(Guid id, Guid userId);
    Task<ShortcutResponse?> UpdateByIdAsync(Guid id, SaveShortcutRequest request, Guid userId);
    Task<bool> DeleteByIdAsync(Guid id, Guid userId);
    Task<IReadOnlyList<ShortcutResponse>> ReorderAsync(IReadOnlyList<Guid> ids, Guid userId);
}
