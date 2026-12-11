using Finance.Entities;
using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Features.Categories;
using Finance.Features.Tags;
using Finance.Shared;

namespace Finance.Features.Shortcuts;

public class ShortcutService : IShortcutService
{
    // A row of buttons: more than this stops being a shortcut
    public const int MaxShortcuts = 12;

    private readonly IShortcutRepository _repository;
    private readonly IAccountRepository _accountRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly ITagRepository _tagRepository;

    public ShortcutService(
        IShortcutRepository repository,
        IAccountRepository accountRepository,
        ICategoryRepository categoryRepository,
        ITagRepository tagRepository)
    {
        _repository = repository;
        _accountRepository = accountRepository;
        _categoryRepository = categoryRepository;
        _tagRepository = tagRepository;
    }

    public async Task<ShortcutResponse> CreateAsync(SaveShortcutRequest request, Guid userId)
    {
        var all = await _repository.GetAllByUserIdAsync(userId);
        if (all.Count >= MaxShortcuts)
        {
            throw new ArgumentException($"At most {MaxShortcuts} shortcuts.");
        }
        await ValidateAsync(request, userId);

        var shortcut = new Shortcut { UserId = userId, Position = all.Count == 0 ? 0 : all.Max(s => s.Position) + 1 };
        Apply(shortcut, request);
        _repository.Add(shortcut);
        await _repository.SaveChangesAsync();
        return MapToResponse(shortcut);
    }

    public async Task<IReadOnlyList<ShortcutResponse>> GetAllByUserIdAsync(Guid userId)
    {
        return (await _repository.GetAllByUserIdAsync(userId)).Select(MapToResponse).ToList();
    }

    public async Task<ShortcutResponse?> GetByIdAsync(Guid id, Guid userId)
    {
        var shortcut = await _repository.GetByIdAsync(id, userId);
        return shortcut == null ? null : MapToResponse(shortcut);
    }

    public async Task<ShortcutResponse?> UpdateByIdAsync(Guid id, SaveShortcutRequest request, Guid userId)
    {
        var shortcut = await _repository.GetByIdAsync(id, userId);
        if (shortcut == null)
        {
            return null;
        }

        await ValidateAsync(request, userId, shortcut.Id);
        Apply(shortcut, request);
        shortcut.UpdatedAt = DateTime.UtcNow;
        await _repository.SaveChangesAsync();
        return MapToResponse(shortcut);
    }

    public async Task<bool> DeleteByIdAsync(Guid id, Guid userId)
    {
        var shortcut = await _repository.GetByIdAsync(id, userId);
        if (shortcut == null)
        {
            return false;
        }

        _repository.Remove(shortcut);
        await _repository.SaveChangesAsync();
        return true;
    }

    // The list must have every shortcut of the user exactly once
    public async Task<IReadOnlyList<ShortcutResponse>> ReorderAsync(IReadOnlyList<Guid> ids, Guid userId)
    {
        var all = await _repository.GetAllByUserIdAsync(userId, tracking: true);
        if (ids.Count != all.Count || ids.Distinct().Count() != ids.Count || all.Any(s => !ids.Contains(s.Id)))
        {
            throw new ArgumentException("The order must list each shortcut once.");
        }

        foreach (var shortcut in all)
        {
            shortcut.Position = ids.ToList().IndexOf(shortcut.Id);
        }
        await _repository.SaveChangesAsync();
        return all.OrderBy(s => s.Position).Select(MapToResponse).ToList();
    }

    private async Task ValidateAsync(SaveShortcutRequest request, Guid userId, Guid? exceptId = null)
    {
        var name = request.Name.Trim();
        if (await _repository.ExistsByNameAsync(name, userId, exceptId))
        {
            throw new ConflictException("A shortcut with this name already exists.");
        }

        // [Required] guarantees both
        var type = request.Type!.Value;
        if (await _accountRepository.GetByIdAsync(request.AccountId!.Value, userId) is null)
        {
            throw new ArgumentException("Account not found.");
        }

        if (request.CategoryId is not null)
        {
            var category = await _categoryRepository.GetByIdAsync(request.CategoryId.Value, userId)
                ?? throw new ArgumentException("Category not found.");
            if (category.Type != type)
            {
                throw new ArgumentException("The category must be of the shortcut's type.");
            }
        }

        if (request.TagId is not null)
        {
            if (type != CategoryType.Expense)
            {
                throw new ArgumentException("Only an expense shortcut can have a tag.");
            }
            if (await _tagRepository.GetByIdAsync(request.TagId.Value, userId) is null)
            {
                throw new ArgumentException("Tag not found.");
            }
        }
    }

    private static void Apply(Shortcut shortcut, SaveShortcutRequest request)
    {
        shortcut.Name = request.Name.Trim();
        shortcut.Type = request.Type!.Value;
        shortcut.AccountId = request.AccountId!.Value;
        shortcut.CategoryId = request.CategoryId;
        shortcut.TagId = request.TagId;
        shortcut.Amount = request.Amount;
        shortcut.Description = request.Description?.Trim() ?? "";
    }

    private static ShortcutResponse MapToResponse(Shortcut s)
    {
        return new ShortcutResponse(
            s.Id, s.Name, s.Type, s.AccountId, s.CategoryId, s.TagId, s.Amount, s.Description, s.Position);
    }
}
