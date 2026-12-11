using Finance.Entities;
using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Features.Categories;
using Finance.Features.Expenses;
using Finance.Features.Incomes;
using Finance.Features.QuickEntry;
using Finance.Features.Tags;
using NSubstitute;

namespace Finance.Tests.Features.QuickEntry;

public class QuickEntryServiceTests
{
    private static readonly DateOnly Today = new(2026, 12, 11);
    private readonly Guid _userId = Guid.NewGuid();
    private readonly ICategoryRepository _categories = Substitute.For<ICategoryRepository>();
    private readonly ITagRepository _tags = Substitute.For<ITagRepository>();
    private readonly IAccountRepository _accounts = Substitute.For<IAccountRepository>();
    private readonly IExpenseService _expenseService = Substitute.For<IExpenseService>();
    private readonly IIncomeService _incomeService = Substitute.For<IIncomeService>();
    private readonly QuickEntryService _service;

    private readonly Category _comida;
    private readonly Category _bebidas;
    private readonly Category _lanches;
    private readonly Category _salario;
    private readonly Tag _coca;
    private readonly Tag _pdq;
    private readonly Account _picpay;

    public QuickEntryServiceTests()
    {
        _comida = new Category { Id = Guid.NewGuid(), Name = "Comida", Type = CategoryType.Expense };
        _bebidas = new Category { Id = Guid.NewGuid(), Name = "Bebidas", Type = CategoryType.Expense, ParentId = _comida.Id };
        _lanches = new Category { Id = Guid.NewGuid(), Name = "Lanches", Type = CategoryType.Expense, ParentId = _comida.Id };
        _salario = new Category { Id = Guid.NewGuid(), Name = "Salário", Type = CategoryType.Income };
        _coca = new Tag { Id = Guid.NewGuid(), Name = "Coca", DefaultCategoryId = _bebidas.Id };
        _coca.Aliases.Add(new TagAlias { Alias = "coca-cola" });
        _pdq = new Tag { Id = Guid.NewGuid(), Name = "Pão de queijo", DefaultCategoryId = _lanches.Id };
        _pdq.Aliases.Add(new TagAlias { Alias = "pdq" });
        _picpay = new Account { Id = Guid.NewGuid(), Name = "Picpay" };

        _categories.GetAllByUserIdAsync(_userId).Returns([_comida, _bebidas, _lanches, _salario]);
        _tags.GetAllByUserIdAsync(_userId).Returns([_coca, _pdq]);
        _accounts.GetAllByUserIdAsync(_userId).Returns([_picpay]);
        _expenseService.CreateAsync(Arg.Any<CreateExpenseRequest>(), _userId)
            .Returns(new ExpenseResponse(Guid.NewGuid(), _picpay.Id, null, 1, "", Today, DateTime.UtcNow, []));
        _incomeService.CreateAsync(Arg.Any<CreateIncomeRequest>(), _userId)
            .Returns(new IncomeResponse(Guid.NewGuid(), _picpay.Id, null, 1, "", Today, DateTime.UtcNow));

        _service = new QuickEntryService(_categories, _tags, _accounts, _expenseService, _incomeService);
    }

    [Fact]
    public async Task PreviewAsync_Ready_WithNamesAndTheReferenceDay()
    {
        var preview = await _service.PreviewAsync(_userId, "8,75 coca-cola picpay", Today);

        Assert.True(preview.Ready);
        Assert.Equal(CategoryType.Expense, preview.Type);
        Assert.Equal(8.75m, preview.Amount);
        Assert.Equal("Picpay", preview.AccountName);
        Assert.Equal("Comida › Bebidas", preview.CategoryName);
        Assert.Equal("Coca", preview.TagName);
        Assert.Equal(Today, preview.Date);
        Assert.Equal("Coca", preview.Description);
    }

    [Fact]
    public async Task PreviewAsync_WithoutAmountAndAccount_SaysWhatIsMissing()
    {
        var preview = await _service.PreviewAsync(_userId, "coca", Today);

        Assert.False(preview.Ready);
        Assert.Equal(2, preview.Missing.Count);
        Assert.Contains("o valor", preview.Missing);
        Assert.StartsWith("a conta", preview.Missing[1]);
    }

    [Fact]
    public async Task PreviewAsync_MixedThatDoesNotAddUp_SaysTheSums()
    {
        var preview = await _service.PreviewAsync(_userId, "20 comida picpay = 10 coca + 5 pdq", Today);

        Assert.Equal(["os itens somam R$ 15,00, mas o total é R$ 20,00"], preview.Missing);
        Assert.Equal("Comida › Lanches", preview.Items![1].CategoryName);
    }

    [Fact]
    public async Task PreviewAsync_MixedWithOneItem_IsNotReady()
    {
        var preview = await _service.PreviewAsync(_userId, "10 picpay = 10 coca", Today);

        Assert.Contains("uma compra mista tem de 2 a 20 itens", preview.Missing);
    }

    [Fact]
    public async Task PreviewAsync_ItemWithoutCategory_IsNotReady()
    {
        var preview = await _service.PreviewAsync(_userId, "10 picpay = 5 coca + 5 chiclete", Today);

        Assert.Equal(["a categoria de cada item"], preview.Missing);
    }

    [Fact]
    public async Task SaveAsync_Expense_SendsCategoryTagAndDate()
    {
        var preview = await _service.PreviewAsync(_userId, "8,75 coca picpay ontem", Today);

        await _service.SaveAsync(_userId, preview);

        await _expenseService.Received(1).CreateAsync(
            Arg.Is<CreateExpenseRequest>(r =>
                r.AccountId == _picpay.Id && r.Amount == 8.75m && r.Date == Today.AddDays(-1)
                && r.CategoryId == _bebidas.Id && r.TagId == _coca.Id && r.Items == null && r.Description == "Coca"),
            _userId);
    }

    [Fact]
    public async Task SaveAsync_Mixed_SendsTheItemsWithoutCategoryOrTagOnTheEntry()
    {
        var preview = await _service.PreviewAsync(_userId, "15 comida picpay = 10 coca + 5 pdq", Today);

        await _service.SaveAsync(_userId, preview);

        await _expenseService.Received(1).CreateAsync(
            Arg.Is<CreateExpenseRequest>(r =>
                r.CategoryId == null && r.TagId == null && r.Items!.Count == 2
                && r.Items[0].CategoryId == _bebidas.Id && r.Items[0].TagId == _coca.Id && r.Items[0].Amount == 10m
                && r.Items[0].Description == null
                && r.Items[1].CategoryId == _lanches.Id && r.Items[1].Amount == 5m),
            _userId);
    }

    [Fact]
    public async Task SaveAsync_Income()
    {
        var preview = await _service.PreviewAsync(_userId, "1897,03 salário picpay", Today);

        await _service.SaveAsync(_userId, preview);

        await _incomeService.Received(1).CreateAsync(
            Arg.Is<CreateIncomeRequest>(r => r.Amount == 1897.03m && r.CategoryId == _salario.Id && r.AccountId == _picpay.Id),
            _userId);
        await _expenseService.DidNotReceive().CreateAsync(Arg.Any<CreateExpenseRequest>(), Arg.Any<Guid>());
    }

    [Fact]
    public async Task SaveAsync_NotReady_Throws()
    {
        var preview = await _service.PreviewAsync(_userId, "coca", Today);

        await Assert.ThrowsAsync<ArgumentException>(() => _service.SaveAsync(_userId, preview));
    }
}
