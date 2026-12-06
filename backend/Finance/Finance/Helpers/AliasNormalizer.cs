namespace Finance.Helpers;

public static class AliasNormalizer
{
    public const int MaxLength = 30;

    // Aliases are stored in lowercase, so "PDQ" and "pdq" are the same alias
    public static string Normalize(string alias) => alias.Trim().ToLowerInvariant();
}
