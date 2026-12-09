using Finance.Entities;
using Finance.Enums;
using Finance.Features.Categories;
using Finance.Shared;
using NSubstitute;

namespace Finance.Tests.Features.Categories;

public class CategoryServiceTests
{
    private readonly ICategoryRepository _repository = Substitute.For<ICategoryRepository>();
    private readonly CategoryService _service;
    private readonly Guid _userId = Guid.NewGuid();

    public CategoryServiceTests()
    {
        _service = new CategoryService(_repository);
    }

    [Fact]
    public async Task CreateAsync_ThrowsConflict_WhenNameAndTypeAlreadyExist()
    {
        _repository.ExistsByNameAsync("Mercado", CategoryType.Expense, _userId).Returns(true);

        await Assert.ThrowsAsync<ConflictException>(
            () => _service.CreateAsync(new CreateCategoryRequest("Mercado", CategoryType.Expense), _userId));

        _repository.DidNotReceive().Add(Arg.Any<Category>());
    }

    [Fact]
    public async Task CreateAsync_AllowsSameNameWithDifferentType()
    {
        _repository.ExistsByNameAsync("Outros", CategoryType.Expense, _userId).Returns(true);
        _repository.ExistsByNameAsync("Outros", CategoryType.Income, _userId).Returns(false);

        var result = await _service.CreateAsync(new CreateCategoryRequest("Outros", CategoryType.Income), _userId);

        Assert.Equal(CategoryType.Income, result.Type);
        _repository.Received(1).Add(Arg.Is<Category>(c => c.UserId == _userId && c.Type == CategoryType.Income));
    }

    [Fact]
    public async Task UpdateByIdAsync_ReturnsNull_WhenCategoryNotFound()
    {
        var id = Guid.NewGuid();
        _repository.GetByIdAsync(id, _userId).Returns((Category?)null);

        var result = await _service.UpdateByIdAsync(id, new UpdateCategoryRequest("Lazer"), _userId);

        Assert.Null(result);
    }

    [Fact]
    public async Task UpdateByIdAsync_ThrowsConflict_WhenNameIsUsedBySameType()
    {
        var category = new Category { Id = Guid.NewGuid(), UserId = _userId, Name = "Mercado", Type = CategoryType.Expense };
        _repository.GetByIdAsync(category.Id, _userId).Returns(category);
        _repository.ExistsByNameAsync("Lazer", CategoryType.Expense, _userId).Returns(true);

        await Assert.ThrowsAsync<ConflictException>(
            () => _service.UpdateByIdAsync(category.Id, new UpdateCategoryRequest("Lazer"), _userId));

        Assert.Equal("Mercado", category.Name);
    }

    [Fact]
    public async Task UpdateByIdAsync_RenamesCategory()
    {
        var category = new Category { Id = Guid.NewGuid(), UserId = _userId, Name = "Mercado", Type = CategoryType.Expense };
        _repository.GetByIdAsync(category.Id, _userId).Returns(category);

        var result = await _service.UpdateByIdAsync(category.Id, new UpdateCategoryRequest("Supermercado"), _userId);

        Assert.NotNull(result);
        Assert.Equal("Supermercado", result.Name);
        Assert.NotNull(category.UpdatedAt);
    }

    [Fact]
    public async Task CreateAsync_NormalizesAndDeduplicatesAliases()
    {
        _repository.GetAliasesInUseAsync(Arg.Any<IEnumerable<string>>(), _userId, null).Returns([]);

        var result = await _service.CreateAsync(
            new CreateCategoryRequest("Pão de queijo", CategoryType.Expense, ["PDQ", " pdq ", "Queijo"]), _userId);

        Assert.Equal(["pdq", "queijo"], result.Aliases);
        _repository.Received(1).Add(Arg.Is<Category>(c =>
            c.Aliases.Count == 2 && c.Aliases.All(a => a.UserId == _userId)));
    }

    [Fact]
    public async Task CreateAsync_JoinsRepeatedSpacesInAliases()
    {
        _repository.GetAliasesInUseAsync(Arg.Any<IEnumerable<string>>(), _userId, null).Returns([]);

        var result = await _service.CreateAsync(
            new CreateCategoryRequest("Pão de queijo", CategoryType.Expense, ["  Pao   de\tQueijo ", "pao de queijo"]), _userId);

        Assert.Equal(["pao de queijo"], result.Aliases);
    }

    [Fact]
    public async Task CreateAsync_ThrowsConflict_WhenAliasIsUsedByAnotherCategory()
    {
        var other = new Category { Id = Guid.NewGuid(), UserId = _userId, Name = "Padaria" };
        _repository.GetAliasesInUseAsync(Arg.Any<IEnumerable<string>>(), _userId, null)
            .Returns([new CategoryAlias { Alias = "pdq", Category = other, CategoryId = other.Id, UserId = _userId }]);

        var error = await Assert.ThrowsAsync<ConflictException>(
            () => _service.CreateAsync(new CreateCategoryRequest("Pão de queijo", CategoryType.Expense, ["pdq"]), _userId));

        Assert.Contains("Padaria", error.Message);
        _repository.DidNotReceive().Add(Arg.Any<Category>());
    }

    [Fact]
    public async Task UpdateByIdAsync_KeepsAliases_WhenNotInformed()
    {
        var category = new Category { Id = Guid.NewGuid(), UserId = _userId, Name = "Mercado", Type = CategoryType.Expense };
        category.Aliases.Add(new CategoryAlias { Alias = "mkt", UserId = _userId });
        _repository.GetByIdAsync(category.Id, _userId).Returns(category);

        var result = await _service.UpdateByIdAsync(category.Id, new UpdateCategoryRequest("Mercado"), _userId);

        Assert.NotNull(result);
        Assert.Equal(["mkt"], result.Aliases);
        await _repository.DidNotReceive().GetAliasesInUseAsync(Arg.Any<IEnumerable<string>>(), Arg.Any<Guid>(), Arg.Any<Guid?>());
    }

    [Fact]
    public async Task UpdateByIdAsync_ReplacesAliases_KeepingTheOnesStillWanted()
    {
        var category = new Category { Id = Guid.NewGuid(), UserId = _userId, Name = "Mercado", Type = CategoryType.Expense };
        var kept = new CategoryAlias { Alias = "mkt", UserId = _userId };
        category.Aliases.Add(kept);
        category.Aliases.Add(new CategoryAlias { Alias = "old", UserId = _userId });
        _repository.GetByIdAsync(category.Id, _userId).Returns(category);
        _repository.GetAliasesInUseAsync(Arg.Any<IEnumerable<string>>(), _userId, category.Id).Returns([]);

        var result = await _service.UpdateByIdAsync(category.Id, new UpdateCategoryRequest("Mercado", ["MKT", "super"]), _userId);

        Assert.NotNull(result);
        Assert.Equal(["mkt", "super"], result.Aliases);
        Assert.Contains(kept, category.Aliases); // same row, not deleted and recreated
    }

    [Fact]
    public async Task UpdateByIdAsync_RemovesAllAliases_WhenListIsEmpty()
    {
        var category = new Category { Id = Guid.NewGuid(), UserId = _userId, Name = "Mercado", Type = CategoryType.Expense };
        category.Aliases.Add(new CategoryAlias { Alias = "mkt", UserId = _userId });
        _repository.GetByIdAsync(category.Id, _userId).Returns(category);

        var result = await _service.UpdateByIdAsync(category.Id, new UpdateCategoryRequest("Mercado", []), _userId);

        Assert.NotNull(result);
        Assert.Empty(result.Aliases);
    }

    [Fact]
    public async Task CreateAsync_SavesColorInLowercase()
    {
        var result = await _service.CreateAsync(new CreateCategoryRequest("Comida", CategoryType.Expense, Color: "#D1495B"), _userId);

        Assert.Equal("#d1495b", result.Color);
        Assert.Null(result.ParentId);
    }

    [Fact]
    public async Task UpdateByIdAsync_ReplacesColor_RemovingItWhenNull()
    {
        var category = new Category { Id = Guid.NewGuid(), UserId = _userId, Name = "Comida", Type = CategoryType.Expense, Color = "#d1495b" };
        _repository.GetByIdAsync(category.Id, _userId).Returns(category);

        var result = await _service.UpdateByIdAsync(category.Id, new UpdateCategoryRequest("Comida"), _userId);

        Assert.NotNull(result);
        Assert.Null(result.Color);
    }

    private Category Group(string name = "Comida", CategoryType type = CategoryType.Expense, Guid? parentId = null)
    {
        var group = new Category { Id = Guid.NewGuid(), UserId = _userId, Name = name, Type = type, ParentId = parentId };
        _repository.GetByIdAsync(group.Id, _userId).Returns(group);
        return group;
    }

    [Fact]
    public async Task CreateAsync_AddsSubcategory_WhenGroupIsValid()
    {
        var group = Group();

        var result = await _service.CreateAsync(new CreateCategoryRequest("Mercado", CategoryType.Expense, ParentId: group.Id), _userId);

        Assert.Equal(group.Id, result.ParentId);
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenGroupNotFound()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(
            new CreateCategoryRequest("Mercado", CategoryType.Expense, ParentId: Guid.NewGuid()), _userId));

        _repository.DidNotReceive().Add(Arg.Any<Category>());
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenGroupHasAnotherType()
    {
        var group = Group("Renda", CategoryType.Income);

        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(
            new CreateCategoryRequest("Mercado", CategoryType.Expense, ParentId: group.Id), _userId));
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenGroupIsASubcategory()
    {
        var subcategory = Group("Mercado", parentId: Guid.NewGuid());

        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(
            new CreateCategoryRequest("Hortifruti", CategoryType.Expense, ParentId: subcategory.Id), _userId));
    }

    [Fact]
    public async Task UpdateByIdAsync_Throws_WhenCategoryIsItsOwnGroup()
    {
        var category = Group();

        await Assert.ThrowsAsync<ArgumentException>(() => _service.UpdateByIdAsync(
            category.Id, new UpdateCategoryRequest("Comida", ParentId: category.Id), _userId));
    }

    [Fact]
    public async Task UpdateByIdAsync_Throws_WhenCategoryWithSubcategoriesGoesIntoAGroup()
    {
        var category = Group("Comida");
        var otherGroup = Group("Casa");
        _repository.HasChildrenAsync(category.Id).Returns(true);

        await Assert.ThrowsAsync<ArgumentException>(() => _service.UpdateByIdAsync(
            category.Id, new UpdateCategoryRequest("Comida", ParentId: otherGroup.Id), _userId));

        Assert.Null(category.ParentId);
    }

    [Fact]
    public async Task UpdateByIdAsync_TakesCategoryOutOfItsGroup_WhenParentIsNull()
    {
        var category = Group("Mercado", parentId: Guid.NewGuid());

        var result = await _service.UpdateByIdAsync(category.Id, new UpdateCategoryRequest("Mercado"), _userId);

        Assert.NotNull(result);
        Assert.Null(result.ParentId);
    }

    [Fact]
    public async Task DeleteByIdAsync_ThrowsConflict_WhenCategoryHasSubcategories()
    {
        var group = Group();
        _repository.HasChildrenAsync(group.Id).Returns(true);

        await Assert.ThrowsAsync<ConflictException>(() => _service.DeleteByIdAsync(group.Id, _userId));

        _repository.DidNotReceive().Remove(Arg.Any<Category>());
    }

    [Fact]
    public async Task DeleteByIdAsync_ReturnsFalse_WhenCategoryNotFound()
    {
        var id = Guid.NewGuid();
        _repository.GetByIdAsync(id, _userId).Returns((Category?)null);

        var result = await _service.DeleteByIdAsync(id, _userId);

        Assert.False(result);
        _repository.DidNotReceive().Remove(Arg.Any<Category>());
    }

    // The quick entry finds tags and categories by name: one name can't be both
    [Fact]
    public async Task CreateAsync_ThrowsConflict_WhenAnAliasIsATag()
    {
        _repository.FindTagByNameAsync(Arg.Is<IReadOnlyList<string>>(n => n.Contains("coca")), _userId)
            .Returns(new Tag { Name = "Coca" });

        var error = await Assert.ThrowsAsync<ConflictException>(() => _service.CreateAsync(
            new CreateCategoryRequest("Bebidas", CategoryType.Expense, ["coca"]), _userId));

        Assert.Contains("Coca", error.Message);
        _repository.DidNotReceive().Add(Arg.Any<Category>());
    }
}
