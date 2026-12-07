using System.ComponentModel.DataAnnotations;
using Finance.Features.Categories;

namespace Finance.Tests.Features.Categories;

public class ValidAliasesAttributeTests
{
    private static bool IsValid(object? value)
    {
        var context = new ValidationContext(new object()) { MemberName = "Aliases" };
        return new ValidAliasesAttribute().GetValidationResult(value, context) == ValidationResult.Success;
    }

    [Fact]
    public void AcceptsNull_SoTheFieldStaysOptional()
    {
        Assert.True(IsValid(null));
    }

    [Fact]
    public void AcceptsShortAliases()
    {
        Assert.True(IsValid(new List<string> { "pdq", "pão", "uber-eats", " mkt ", "99" }));
    }

    [Fact]
    public void AcceptsAliasesWithSpacesBetweenWords()
    {
        Assert.True(IsValid(new List<string> { "pao de queijo", "p. queijo", "pão q" }));
    }

    [Fact]
    public void CountsTheLengthAfterJoiningRepeatedSpaces()
    {
        // 34 characters as typed, 21 once trimmed and the repeated spaces become one
        Assert.True(IsValid(new List<string> { "pao          de queijo mineiro" + "    " }));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abcdefghijklmnopqrstuvwxyz12345")] // 31 characters
    public void RejectsInvalidAlias(string alias)
    {
        Assert.False(IsValid(new List<string> { alias }));
    }

    [Fact]
    public void RejectsMoreThanTenAliases()
    {
        Assert.False(IsValid(Enumerable.Range(1, 11).Select(i => $"a{i}").ToList()));
    }
}
