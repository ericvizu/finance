using System.Text.RegularExpressions;

namespace Finance.Features.Categories;

public static partial class AliasNormalizer
{
    public const int MaxLength = 30;

    // Aliases are stored in lowercase with single spaces, so "PDQ" = "pdq" and "Pao  de queijo" = "pao de queijo"
    public static string Normalize(string alias) => Whitespace().Replace(alias.Trim(), " ").ToLowerInvariant();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
