using Finance.Entities;
using Finance.Enums;
using Finance.Features.Categories;
using Finance.Features.Tags;
using Finance.Shared;
using NSubstitute;

namespace Finance.Tests.Features.Tags;

public class TagServiceTests
{
    private readonly ITagRepository _repository = Substitute.For<ITagRepository>();
    private readonly ICategoryRepository _categoryRepository = Substitute.For<ICategoryRepository>();
    private readonly TagService _service;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Category _bebidas;

    public TagServiceTests()
    {
        _service = new TagService(_repository, _categoryRepository);
        _bebidas = new Category { Id = Guid.NewGuid(), UserId = _userId, Name = "Bebidas", Type = CategoryType.Expense };
        _categoryRepository.GetByIdAsync(_bebidas.Id, _userId).Returns(_bebidas);
    }

    [Fact]
    public async Task CreateAsync_SavesTheTag_WithNormalizedAliases_WithoutTheName()
    {
        var result = await _service.CreateAsync(
            new SaveTagRequest(" Coca ", ["COCA-COLA", "coca", "coca-cola"], _bebidas.Id), _userId);

        Assert.Equal("Coca", result.Name);
        Assert.Equal(["coca-cola"], result.Aliases);
        Assert.Equal(_bebidas.Id, result.DefaultCategoryId);
        await _repository.Received(1).FindNameInUseAsync(
            Arg.Is<IReadOnlyList<string>>(n => n.SequenceEqual(new[] { "coca", "coca-cola" })), _userId, null, null);
        _repository.Received(1).Add(Arg.Is<Tag>(t => t.UserId == _userId && t.Aliases.Count == 1));
    }

    [Fact]
    public async Task CreateAsync_ThrowsConflict_WhenANameIsInUse()
    {
        _repository.FindNameInUseAsync(Arg.Any<IReadOnlyList<string>>(), _userId, null, null)
            .Returns(new NameConflict("'coca' is already an alias of the category 'Coca-Cola'."));

        var error = await Assert.ThrowsAsync<ConflictException>(
            () => _service.CreateAsync(new SaveTagRequest("Coca"), _userId));

        Assert.Contains("Coca-Cola", error.Message);
        _repository.DidNotReceive().Add(Arg.Any<Tag>());
    }

    [Fact]
    public async Task CreateAsync_RejectsAnIncomeCategoryAsDefault()
    {
        var salary = new Category { Id = Guid.NewGuid(), UserId = _userId, Name = "Salário", Type = CategoryType.Income };
        _categoryRepository.GetByIdAsync(salary.Id, _userId).Returns(salary);

        await Assert.ThrowsAsync<ArgumentException>(
            () => _service.CreateAsync(new SaveTagRequest("Coca", null, salary.Id), _userId));
    }

    [Fact]
    public async Task ConvertCategoryAsync_MovesTheCategory_IntoATagWithItsAliases()
    {
        var cocaCola = new Category
        {
            Id = Guid.NewGuid(), UserId = _userId, Name = "Coca-Cola", Type = CategoryType.Expense,
            Aliases = [new CategoryAlias { Alias = "coca" }]
        };
        _categoryRepository.GetByIdAsync(cocaCola.Id, _userId).Returns(cocaCola);

        var result = await _service.ConvertCategoryAsync(
            cocaCola.Id, new ConvertCategoryToTagRequest(_bebidas.Id, "Coca"), _userId);

        // "coca" is now the tag's name, so it isn't kept as an alias too
        Assert.Equal("Coca", result.Name);
        Assert.Empty(result.Aliases);
        Assert.Equal(_bebidas.Id, result.DefaultCategoryId);
        await _repository.Received(1).FindNameInUseAsync(
            Arg.Any<IReadOnlyList<string>>(), _userId, null, cocaCola.Id);
        await _repository.Received(1).ConvertCategoryAsync(
            cocaCola, Arg.Is<Tag>(t => t.Name == "Coca" && t.DefaultCategoryId == _bebidas.Id), _bebidas.Id);
    }

    [Fact]
    public async Task ConvertCategoryAsync_KeepsTheCategoryName_WhenNoNameIsGiven()
    {
        var energetico = new Category
        {
            Id = Guid.NewGuid(), UserId = _userId, Name = "Energético", Type = CategoryType.Expense,
            Aliases = [new CategoryAlias { Alias = "monster" }]
        };
        _categoryRepository.GetByIdAsync(energetico.Id, _userId).Returns(energetico);

        var result = await _service.ConvertCategoryAsync(
            energetico.Id, new ConvertCategoryToTagRequest(_bebidas.Id), _userId);

        Assert.Equal("Energético", result.Name);
        Assert.Equal(["monster"], result.Aliases);
    }

    [Fact]
    public async Task ConvertCategoryAsync_RejectsAGroupWithSubcategories()
    {
        var comida = new Category { Id = Guid.NewGuid(), UserId = _userId, Name = "Comida", Type = CategoryType.Expense };
        _categoryRepository.GetByIdAsync(comida.Id, _userId).Returns(comida);
        _categoryRepository.HasChildrenAsync(comida.Id).Returns(true);

        await Assert.ThrowsAsync<ArgumentException>(
            () => _service.ConvertCategoryAsync(comida.Id, new ConvertCategoryToTagRequest(_bebidas.Id), _userId));
        await _repository.DidNotReceive().ConvertCategoryAsync(Arg.Any<Category>(), Arg.Any<Tag>(), Arg.Any<Guid>());
    }

    [Fact]
    public async Task ConvertCategoryAsync_RejectsTheSameCategoryAsTarget()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => _service.ConvertCategoryAsync(_bebidas.Id, new ConvertCategoryToTagRequest(_bebidas.Id), _userId));
    }

    [Fact]
    public async Task GetTotalsAsync_RejectsAnInvertedPeriod()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => _service.GetTotalsAsync(_userId, new DateOnly(2026, 12, 31), new DateOnly(2026, 12, 1)));
    }
}
