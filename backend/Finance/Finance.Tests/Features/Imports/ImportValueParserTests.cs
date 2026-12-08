using Finance.Enums;
using Finance.Features.Imports;

namespace Finance.Tests.Features.Imports;

public class ImportValueParserTests
{
    [Theory]
    [InlineData("32,50", 32.50)]
    [InlineData("1.234,56", 1234.56)]
    [InlineData("1234.56", 1234.56)]
    [InlineData("1,234.56", 1234.56)]
    [InlineData("R$ 1.500", 1500)]
    [InlineData("1.234.567", 1234567)]
    [InlineData("12.5", 12.5)]
    [InlineData("10", 10)]
    [InlineData("-5,00", -5)]
    [InlineData("0,005", 0.01)]
    public void ParseAmount_ReadsTheWaysPeopleTypeMoney(string text, double expected)
    {
        Assert.Equal((decimal)expected, ImportValueParser.ParseAmount(text));
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("12,50 reais")]
    public void ParseAmount_ReturnsNull_WhenItIsNotANumber(string text)
    {
        Assert.Null(ImportValueParser.ParseAmount(text));
    }

    [Theory]
    [InlineData("31/12/2026")]
    [InlineData("31/12/26")]
    [InlineData("2026-12-31")]
    [InlineData(" 31/12/2026 ")]
    public void ParseDate_ReadsDayMonthYearAndIso(string text)
    {
        Assert.Equal(new DateOnly(2026, 12, 31), ImportValueParser.ParseDate(text));
    }

    [Theory]
    [InlineData("12/31/2026")]
    [InlineData("ontem")]
    public void ParseDate_ReturnsNull_WhenItIsNotADate(string text)
    {
        Assert.Null(ImportValueParser.ParseDate(text));
    }

    [Theory]
    [InlineData("", CategoryType.Expense)]
    [InlineData("Despesa", CategoryType.Expense)]
    [InlineData("SAÍDA", CategoryType.Expense)]
    [InlineData("receita", CategoryType.Income)]
    [InlineData("R", CategoryType.Income)]
    [InlineData("Entrada", CategoryType.Income)]
    [InlineData("transferência", null)]
    public void ParseType_ReadsDespesaAndReceita_EmptyIsExpense(string text, CategoryType? expected)
    {
        Assert.Equal(expected, ImportValueParser.ParseType(text));
    }

    [Fact]
    public void Normalize_IgnoresCaseAccentsAndExtraSpaces()
    {
        Assert.Equal("pao de queijo", ImportValueParser.Normalize("  Pão   de QUEIJO "));
    }
}
