using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Finance.Enums;

namespace Finance.Features.Imports;

// Reads the cells of the template the way people type them in Brazil
public static partial class ImportValueParser
{
    private static readonly string[] DateFormats = ["dd/MM/yyyy", "d/M/yyyy", "dd/MM/yy", "d/M/yy", "yyyy-MM-dd", "dd-MM-yyyy", "dd.MM.yyyy"];

    // For comparing names: no accents, lowercase, single spaces ("  Pão  de Queijo " = "pao de queijo")
    public static string Normalize(string text)
    {
        var decomposed = text.Trim().Normalize(NormalizationForm.FormD);
        var plain = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark))
        {
            plain.Append(c);
        }
        return Whitespace().Replace(plain.ToString().Normalize(NormalizationForm.FormC), " ").ToLowerInvariant();
    }

    // 31/12/2026, 31/12/26, 2026-12-31
    public static DateOnly? ParseDate(string text) =>
        DateOnly.TryParseExact(text.Trim(), DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;

    // 1.234,56 / 1234,56 / 1234.56 / R$ 32,50. With both separators the last one is the decimal; a dot alone is a
    // thousands separator only when followed by groups of three digits (1.234 = 1234, but 12.5 = 12.50)
    public static decimal? ParseAmount(string text)
    {
        var s = text.Replace("R$", "", StringComparison.OrdinalIgnoreCase).Replace(" ", "").Replace(" ", "");
        if (s.Length == 0 || !AmountChars().IsMatch(s))
        {
            return null;
        }

        var comma = s.LastIndexOf(',');
        var dot = s.LastIndexOf('.');
        if (comma >= 0 && dot >= 0)
        {
            s = comma > dot ? s.Replace(".", "").Replace(',', '.') : s.Replace(",", "");
        }
        else if (comma >= 0)
        {
            s = s.Count(c => c == ',') > 1 ? s.Replace(",", "") : s.Replace(',', '.');
        }
        else if (dot >= 0 && ThousandsWithDots().IsMatch(s))
        {
            s = s.Replace(".", "");
        }

        return decimal.TryParse(s, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out var amount)
            ? Math.Round(amount, 2, MidpointRounding.AwayFromZero)
            : null;
    }

    // Empty = expense (most of what is typed in batch); Despesa / D / Saída and Receita / R / Entrada
    public static CategoryType? ParseType(string text) => Normalize(text) switch
    {
        "" or "despesa" or "d" or "saida" or "gasto" or "expense" => CategoryType.Expense,
        "receita" or "r" or "entrada" or "income" => CategoryType.Income,
        _ => null,
    };

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    [GeneratedRegex(@"^-?[\d.,]+$")]
    private static partial Regex AmountChars();

    [GeneratedRegex(@"^-?\d{1,3}(\.\d{3})+$")]
    private static partial Regex ThousandsWithDots();
}
