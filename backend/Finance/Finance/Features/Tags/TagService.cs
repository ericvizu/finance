using Finance.Entities;
using Finance.Enums;
using Finance.Features.Categories;
using Finance.Shared;

namespace Finance.Features.Tags;

public class TagService : ITagService
{
    private readonly ITagRepository _repository;
    private readonly ICategoryRepository _categoryRepository;

    public TagService(ITagRepository repository, ICategoryRepository categoryRepository)
    {
        _repository = repository;
        _categoryRepository = categoryRepository;
    }

    public async Task<TagResponse> CreateAsync(SaveTagRequest request, Guid userId)
    {
        var name = request.Name.Trim();
        var aliases = Aliases(name, request.Aliases);
        await EnsureNamesFreeAsync(name, aliases, userId);
        await EnsureExpenseCategoryAsync(request.DefaultCategoryId, userId);

        var tag = new Tag
        {
            UserId = userId,
            Name = name,
            DefaultCategoryId = request.DefaultCategoryId,
            Aliases = aliases.Select(alias => new TagAlias { UserId = userId, Alias = alias }).ToList()
        };

        _repository.Add(tag);
        await _repository.SaveChangesAsync();
        return MapToResponse(tag);
    }

    public async Task<IReadOnlyList<TagResponse>> GetAllByUserIdAsync(Guid userId)
    {
        return (await _repository.GetAllByUserIdAsync(userId)).Select(MapToResponse).ToList();
    }

    public async Task<TagResponse?> GetByIdAsync(Guid id, Guid userId)
    {
        var tag = await _repository.GetByIdAsync(id, userId);
        return tag == null ? null : MapToResponse(tag);
    }

    public async Task<TagResponse?> UpdateByIdAsync(Guid id, SaveTagRequest request, Guid userId)
    {
        var tag = await _repository.GetByIdAsync(id, userId);
        if (tag == null)
        {
            return null;
        }

        var name = request.Name.Trim();
        // Without the list, the aliases stay as they are
        var aliases = request.Aliases == null
            ? tag.Aliases.Select(a => a.Alias).Where(a => a != AliasNormalizer.Normalize(name)).ToList()
            : Aliases(name, request.Aliases);
        await EnsureNamesFreeAsync(name, aliases, userId, tag.Id);
        if (request.DefaultCategoryId != tag.DefaultCategoryId)
        {
            await EnsureExpenseCategoryAsync(request.DefaultCategoryId, userId);
        }

        foreach (var removed in tag.Aliases.Where(a => !aliases.Contains(a.Alias)).ToList())
        {
            tag.Aliases.Remove(removed);
        }
        foreach (var alias in aliases.Where(w => tag.Aliases.All(a => a.Alias != w)))
        {
            tag.Aliases.Add(new TagAlias { UserId = userId, Alias = alias });
        }

        tag.Name = name;
        tag.DefaultCategoryId = request.DefaultCategoryId;
        tag.UpdatedAt = DateTime.UtcNow;
        await _repository.SaveChangesAsync();
        return MapToResponse(tag);
    }

    // The expenses and items keep their category and amount, just without the tag
    public async Task<bool> DeleteByIdAsync(Guid id, Guid userId)
    {
        var tag = await _repository.GetByIdAsync(id, userId);
        if (tag == null)
        {
            return false;
        }

        _repository.Remove(tag);
        await _repository.SaveChangesAsync();
        return true;
    }

    public async Task<IReadOnlyList<TagTotalResponse>> GetTotalsAsync(Guid userId, DateOnly from, DateOnly to)
    {
        if (from > to)
        {
            throw new ArgumentException("'from' cannot be later than 'to'.");
        }

        return await _repository.GetTotalsAsync(userId, from, to);
    }

    public async Task<TagResponse> ConvertCategoryAsync(Guid categoryId, ConvertCategoryToTagRequest request, Guid userId)
    {
        var category = await _categoryRepository.GetByIdAsync(categoryId, userId)
            ?? throw new NotFoundException("Category not found.");
        if (category.Type != CategoryType.Expense)
        {
            throw new ArgumentException("Only an expense category can become a tag.");
        }
        if (await _categoryRepository.HasChildrenAsync(category.Id))
        {
            throw new ArgumentException("A group with subcategories can't become a tag.");
        }

        // [Required] guarantees the target is informed
        var targetId = request.TargetCategoryId!.Value;
        if (targetId == category.Id)
        {
            throw new ArgumentException("The target category must be another one.");
        }
        await EnsureExpenseCategoryAsync(targetId, userId);

        var name = string.IsNullOrWhiteSpace(request.Name) ? category.Name : request.Name.Trim();
        var aliases = Aliases(name, category.Aliases.Select(a => a.Alias));
        await EnsureNamesFreeAsync(name, aliases, userId, exceptCategoryId: category.Id);

        var tag = new Tag
        {
            UserId = userId,
            Name = name,
            DefaultCategoryId = targetId,
            Aliases = aliases.Select(alias => new TagAlias { UserId = userId, Alias = alias }).ToList()
        };
        await _repository.ConvertCategoryAsync(category, tag, targetId);
        return MapToResponse(tag);
    }

    // Normalized and without repeats; an alias equal to the name is dropped (the name already finds the tag)
    private static List<string> Aliases(string name, IEnumerable<string>? aliases)
    {
        var normalizedName = AliasNormalizer.Normalize(name);
        return (aliases ?? [])
            .Select(AliasNormalizer.Normalize)
            .Where(a => a != normalizedName)
            .Distinct()
            .ToList();
    }

    private async Task EnsureNamesFreeAsync(
        string name, IReadOnlyList<string> aliases, Guid userId, Guid? exceptTagId = null, Guid? exceptCategoryId = null)
    {
        var names = aliases.Prepend(AliasNormalizer.Normalize(name)).ToList();
        var conflict = await _repository.FindNameInUseAsync(names, userId, exceptTagId, exceptCategoryId);
        if (conflict != null)
        {
            throw new ConflictException(conflict.Message);
        }
    }

    private async Task EnsureExpenseCategoryAsync(Guid? categoryId, Guid userId)
    {
        if (categoryId == null)
        {
            return;
        }

        var category = await _categoryRepository.GetByIdAsync(categoryId.Value, userId)
            ?? throw new ArgumentException("Category not found.");
        if (category.Type != CategoryType.Expense)
        {
            throw new ArgumentException("Category must be of type Expense.");
        }
    }

    private static TagResponse MapToResponse(Tag tag)
    {
        return new TagResponse(
            tag.Id, tag.Name, tag.DefaultCategoryId, tag.Aliases.Select(a => a.Alias).Order().ToList(), tag.CreatedAt);
    }
}
