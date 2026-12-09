using Finance.Features.Transactions;

namespace Finance.Tests.Features.Transactions;

public class TransactionListFilterTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void SearchPattern_IsNull_WithoutText(string? search)
    {
        Assert.Null(new TransactionListFilter { Search = search }.SearchPattern());
    }

    [Fact]
    public void SearchPattern_FindsTheTextAnywhere_Trimmed()
    {
        Assert.Equal("%coca%", new TransactionListFilter { Search = "  coca " }.SearchPattern());
    }

    // % and _ typed in the search are literal characters, not wildcards
    [Fact]
    public void SearchPattern_EscapesTheWildcards()
    {
        Assert.Equal(@"%10\% off\_x%", new TransactionListFilter { Search = "10% off_x" }.SearchPattern());
    }
}
