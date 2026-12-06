using System.ComponentModel.DataAnnotations;
using Finance.DTOs.Category;

namespace Finance.Tests.Validation;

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
    public void AcceptsShortAliasesWithoutSpaces()
    {
        Assert.True(IsValid(new List<string> { "pdq", "pão", "uber-eats", " mkt " }));
    }

    [Theory]
    [InlineData("pão de queijo")]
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
