using Finance.Enums;
using Finance.Features.QuickEntry;

namespace Finance.Tests.Features.QuickEntry;

public class QuickEntryParserTests
{
    private static readonly DateOnly Today = new(2026, 12, 11);

    private static readonly QuickCategory Comida = new(Guid.NewGuid(), "Comida", CategoryType.Expense, []);
    private static readonly QuickCategory Bebidas = new(Guid.NewGuid(), "Bebidas", CategoryType.Expense, ["bebida"]);
    private static readonly QuickCategory Lanches = new(Guid.NewGuid(), "Lanches", CategoryType.Expense, []);
    private static readonly QuickCategory Delivery = new(Guid.NewGuid(), "Delivery", CategoryType.Expense, ["ifood"]);
    private static readonly QuickCategory Transporte = new(Guid.NewGuid(), "Transporte", CategoryType.Expense, ["uber"]);
    private static readonly QuickCategory Salario = new(Guid.NewGuid(), "Salário", CategoryType.Income, []);
    private static readonly QuickCategory[] Categories = [Comida, Bebidas, Lanches, Delivery, Transporte, Salario];

    private static readonly QuickTag Coca = new(Guid.NewGuid(), "Coca", ["coca-cola"], Bebidas.Id);
    private static readonly QuickTag Monster = new(Guid.NewGuid(), "Monster", ["energético"], Bebidas.Id);
    private static readonly QuickTag PaoDeQueijo = new(Guid.NewGuid(), "Pão de queijo", ["pdq"], Lanches.Id);
    private static readonly QuickTag[] Tags = [Coca, Monster, PaoDeQueijo];

    private static readonly QuickAccount Picpay = new(Guid.NewGuid(), "Picpay");
    private static readonly QuickAccount PicpaySaldo = new(Guid.NewGuid(), "Picpay saldo");
    private static readonly QuickAccount Nubank = new(Guid.NewGuid(), "Nubank");
    private static readonly QuickAccount[] Accounts = [Picpay, PicpaySaldo, Nubank];

    private static QuickParse Parse(string text) => QuickEntryParser.Parse(text, Categories, Accounts, Today, Tags);

    [Theory]
    [InlineData("7", 7)]
    [InlineData("7,5", 7.5)]
    [InlineData("7,50", 7.5)]
    [InlineData("8,75", 8.75)]
    [InlineData("7.50", 7.5)]
    [InlineData("1.234,56", 1234.56)]
    [InlineData("1.234", 1234)]
    [InlineData("r$7", 7)]
    [InlineData("R$12,3", 12.3)]
    public void ParseAmount_ReadsBrazilianFormats(string text, decimal expected)
    {
        Assert.Equal(expected, QuickEntryParser.ParseAmount(text));
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("7,555")]
    [InlineData("12.34.5")]
    [InlineData("")]
    public void ParseAmount_RefusesWhatIsNotAnAmount(string text)
    {
        Assert.Null(QuickEntryParser.ParseAmount(text));
    }

    [Fact]
    public void Tag_UsesItsDefaultCategoryAndName()
    {
        var parsed = Parse("8,75 coca picpay");

        Assert.Equal(CategoryType.Expense, parsed.Type);
        Assert.Equal(8.75m, parsed.Amount);
        Assert.Equal(Coca.Id, parsed.TagId);
        Assert.Equal(Bebidas.Id, parsed.CategoryId);
        Assert.Equal(Picpay.Id, parsed.AccountId);
        Assert.Null(parsed.Date);
        Assert.Equal("Coca", parsed.Description);
        Assert.Null(parsed.Items);
    }

    [Fact]
    public void Alias_OfAnyOrderAndWithAccents()
    {
        var parsed = Parse("Picpay  ENERGETICO 10");

        Assert.Equal(Monster.Id, parsed.TagId);
        Assert.Equal(10m, parsed.Amount);
        Assert.Equal(Picpay.Id, parsed.AccountId);
    }

    [Fact]
    public void MultiWordAlias_AndCategoryWrittenWins()
    {
        var parsed = Parse("pao de queijo 7 delivery nubank");

        Assert.Equal(PaoDeQueijo.Id, parsed.TagId);
        Assert.Equal(Delivery.Id, parsed.CategoryId);
        Assert.Equal(Nubank.Id, parsed.AccountId);
        Assert.Equal("Pão de queijo", parsed.Description);
    }

    [Fact]
    public void Phrase_MustBeInARow()
    {
        var parsed = Parse("pao de 7 queijo");

        Assert.Null(parsed.TagId);
        Assert.Equal("pao de queijo", parsed.Description);
    }

    [Fact]
    public void LongestAccountName_Wins()
    {
        Assert.Equal(PicpaySaldo.Id, Parse("pdq 7 picpay saldo").AccountId);
        Assert.Equal(Picpay.Id, Parse("pdq 7 picpay").AccountId);
    }

    [Fact]
    public void CategoryAlias_LeavesTheRestAsDescription()
    {
        var parsed = Parse("uber 22,10 nubank ontem casa da mae");

        Assert.Equal(Transporte.Id, parsed.CategoryId);
        Assert.Null(parsed.TagId);
        Assert.Equal(22.10m, parsed.Amount);
        Assert.Equal(new DateOnly(2026, 12, 10), parsed.Date);
        Assert.Equal("casa da mae", parsed.Description);
    }

    [Theory]
    [InlineData("hoje", 2026, 12, 11)]
    [InlineData("anteontem", 2026, 12, 9)]
    [InlineData("05/12", 2026, 12, 5)]
    [InlineData("5/1/2027", 2027, 1, 5)]
    public void Dates(string word, int year, int month, int day)
    {
        Assert.Equal(new DateOnly(year, month, day), Parse($"7 coca {word}").Date);
    }

    [Fact]
    public void InvalidDate_StaysInTheDescription()
    {
        var parsed = Parse("7 coca 31/02");

        Assert.Null(parsed.Date);
        Assert.Equal("31/02", parsed.Description);
    }

    [Fact]
    public void Fillers_AreIgnored()
    {
        var parsed = Parse("15 reais lanche picpay");

        Assert.Equal(15m, parsed.Amount);
        Assert.Equal("lanche", parsed.Description);
    }

    [Fact]
    public void IncomeCategory_MakesAnIncomeAndDropsTheTag()
    {
        var parsed = Parse("1897,03 salário coca picpay saldo");

        Assert.Equal(CategoryType.Income, parsed.Type);
        Assert.Equal(Salario.Id, parsed.CategoryId);
        Assert.Null(parsed.TagId);
        Assert.Equal(PicpaySaldo.Id, parsed.AccountId);
    }

    [Fact]
    public void NothingKnown_HasNoTypeNoCategory()
    {
        var parsed = Parse("presente 50");

        Assert.Null(parsed.Type);
        Assert.Null(parsed.CategoryId);
        Assert.Null(parsed.AccountId);
        Assert.Equal(50m, parsed.Amount);
        Assert.Equal("presente", parsed.Description);
    }

    [Fact]
    public void Mixed_ItemsUseTheirTagsDefaultElseTheHeadCategory()
    {
        var parsed = Parse("15 comida picpay = 10 monster + 5 pdq");

        Assert.Equal(CategoryType.Expense, parsed.Type);
        Assert.Equal(15m, parsed.Amount);
        Assert.Null(parsed.CategoryId);
        Assert.Null(parsed.TagId);
        Assert.Equal(Picpay.Id, parsed.AccountId);
        Assert.Equal("Comida", parsed.Description);
        Assert.NotNull(parsed.Items);
        Assert.Equal(2, parsed.Items.Count);
        Assert.Equal(new QuickItem(Bebidas.Id, Monster.Id, 10m, ""), parsed.Items[0]);
        Assert.Equal(new QuickItem(Lanches.Id, PaoDeQueijo.Id, 5m, ""), parsed.Items[1]);
    }

    [Fact]
    public void Mixed_HeadCategoryForItemsWithoutTheirOwn()
    {
        var parsed = Parse("10 bebidas picpay = 5 guarana + 5 suco");

        Assert.Equal(new QuickItem(Bebidas.Id, null, 5m, "guarana"), parsed.Items![0]);
        Assert.Equal(new QuickItem(Bebidas.Id, null, 5m, "suco"), parsed.Items[1]);
        Assert.Equal("Bebidas", parsed.Description);
    }

    [Fact]
    public void Mixed_WithoutTotal_SumsTheItems()
    {
        var parsed = Parse("mercado nubank ontem = 10 coca + 2,50 pdq");

        Assert.Equal(12.50m, parsed.Amount);
        Assert.Equal("mercado", parsed.Description);
        Assert.Equal(new DateOnly(2026, 12, 10), parsed.Date);
    }

    [Fact]
    public void Mixed_ItemWithoutAmount_LeavesTheTotalOpen()
    {
        var parsed = Parse("mercado nubank = 10 coca + pdq");

        Assert.Null(parsed.Amount);
        Assert.Null(parsed.Items![1].Amount);
    }

    [Fact]
    public void Mixed_IncomeCategoryIsNotInherited()
    {
        var parsed = Parse("10 salário picpay = 5 guarana + 5 suco");

        Assert.All(parsed.Items!, item => Assert.Null(item.CategoryId));
    }
}
