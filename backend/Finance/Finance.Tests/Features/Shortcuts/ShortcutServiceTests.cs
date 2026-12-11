using Finance.Entities;
using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Features.Categories;
using Finance.Features.Shortcuts;
using Finance.Features.Tags;
using Finance.Shared;
using NSubstitute;

namespace Finance.Tests.Features.Shortcuts;

public class ShortcutServiceTests
{
    private readonly IShortcutRepository _repository = Substitute.For<IShortcutRepository>();
    private readonly IAccountRepository _accountRepository = Substitute.For<IAccountRepository>();
    private readonly ICategoryRepository _categoryRepository = Substitute.For<ICategoryRepository>();
    private readonly ITagRepository _tagRepository = Substitute.For<ITagRepository>();
    private readonly ShortcutService _service;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Account _picpay;
    private readonly Category _bebidas;
    private readonly Tag _coca;

    public ShortcutServiceTests()
    {
        _service = new ShortcutService(_repository, _accountRepository, _categoryRepository, _tagRepository);
        _picpay = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Picpay" };
        _bebidas = new Category { Id = Guid.NewGuid(), UserId = _userId, Name = "Bebidas", Type = CategoryType.Expense };
        _coca = new Tag { Id = Guid.NewGuid(), UserId = _userId, Name = "Coca" };
        _accountRepository.GetByIdAsync(_picpay.Id, _userId).Returns(_picpay);
        _categoryRepository.GetByIdAsync(_bebidas.Id, _userId).Returns(_bebidas);
        _tagRepository.GetByIdAsync(_coca.Id, _userId).Returns(_coca);
        _repository.GetAllByUserIdAsync(_userId, Arg.Any<bool>()).Returns([]);
    }

    private SaveShortcutRequest Coca(decimal? amount = 8.75m) =>
        new(" Coca Picpay ", CategoryType.Expense, _picpay.Id, _bebidas.Id, _coca.Id, amount, " Coca ");

    [Fact]
    public async Task CreateAsync_SavesTheShortcut_AtTheEnd()
    {
        _repository.GetAllByUserIdAsync(_userId, Arg.Any<bool>())
            .Returns([new Shortcut { Name = "Uber", Position = 0 }, new Shortcut { Name = "Mercado", Position = 3 }]);

        var result = await _service.CreateAsync(Coca(), _userId);

        Assert.Equal("Coca Picpay", result.Name);
        Assert.Equal("Coca", result.Description);
        Assert.Equal(8.75m, result.Amount);
        Assert.Equal(4, result.Position);
        _repository.Received(1).Add(Arg.Is<Shortcut>(s => s.UserId == _userId && s.TagId == _coca.Id));
    }

    // Uber: everything but the amount, typed each time
    [Fact]
    public async Task CreateAsync_AcceptsAnEmptyAmount()
    {
        var result = await _service.CreateAsync(Coca(amount: null), _userId);

        Assert.Null(result.Amount);
    }

    [Fact]
    public async Task CreateAsync_ThrowsConflict_WhenTheNameIsInUse()
    {
        _repository.ExistsByNameAsync("Coca Picpay", _userId, null).Returns(true);

        await Assert.ThrowsAsync<ConflictException>(() => _service.CreateAsync(Coca(), _userId));
        _repository.DidNotReceive().Add(Arg.Any<Shortcut>());
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenTheAccountIsNotTheUsers()
    {
        var request = Coca() with { AccountId = Guid.NewGuid() };

        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenTheCategoryIsOfTheOtherType()
    {
        var request = Coca() with { Type = CategoryType.Income, TagId = null };

        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenAnIncomeHasATag()
    {
        var salario = new Category { Id = Guid.NewGuid(), UserId = _userId, Name = "Salário", Type = CategoryType.Income };
        _categoryRepository.GetByIdAsync(salario.Id, _userId).Returns(salario);
        var request = Coca() with { Type = CategoryType.Income, CategoryId = salario.Id };

        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenThereAreAlready12()
    {
        _repository.GetAllByUserIdAsync(_userId, Arg.Any<bool>())
            .Returns(Enumerable.Range(0, ShortcutService.MaxShortcuts).Select(i => new Shortcut { Position = i }).ToList());

        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(Coca(), _userId));
    }

    [Fact]
    public async Task ReorderAsync_SetsThePositions_InTheGivenOrder()
    {
        var uber = new Shortcut { Id = Guid.NewGuid(), Name = "Uber", Position = 0 };
        var coca = new Shortcut { Id = Guid.NewGuid(), Name = "Coca", Position = 1 };
        _repository.GetAllByUserIdAsync(_userId, true).Returns([uber, coca]);

        var result = await _service.ReorderAsync([coca.Id, uber.Id], _userId);

        Assert.Equal(["Coca", "Uber"], result.Select(s => s.Name));
        Assert.Equal(0, coca.Position);
        Assert.Equal(1, uber.Position);
    }

    [Fact]
    public async Task ReorderAsync_Throws_WhenAShortcutIsMissing()
    {
        var uber = new Shortcut { Id = Guid.NewGuid(), Name = "Uber" };
        var coca = new Shortcut { Id = Guid.NewGuid(), Name = "Coca" };
        _repository.GetAllByUserIdAsync(_userId, true).Returns([uber, coca]);

        await Assert.ThrowsAsync<ArgumentException>(() => _service.ReorderAsync([coca.Id, coca.Id], _userId));
    }
}
