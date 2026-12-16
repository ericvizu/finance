using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Finance.Enums;

namespace Finance.Features.QuickEntry;

// What the quick entry understands from a text like "pdq 7 picpay" or "uber 22,10 nubank ontem". The same rules as
// the app's quick entry (frontend/src/features/transactions/quickParser.ts): a change in one goes to the other

public record QuickCategory(Guid Id, string Name, CategoryType Type, IReadOnlyList<string> Aliases);

// Tag (Coca, Monster): what was bought. Without a category written, its default category counts
public record QuickTag(Guid Id, string Name, IReadOnlyList<string> Aliases, Guid? DefaultCategoryId);

public record QuickAccount(Guid Id, string Name);

// One item of a mixed purchase written after the "=" ("10 monster + 5 pdq")
public record QuickItem(Guid? CategoryId, Guid? TagId, decimal? Amount, string Description, int? Quantity = null);

public record QuickParse(
    CategoryType? Type,
    decimal? Amount,
    Guid? CategoryId,
    Guid? TagId, // only an expense without items (in a mixed purchase each item has its own)
    Guid? AccountId,
    DateOnly? Date,
    string Description,
    IReadOnlyList<QuickItem>? Items, // items written after the "="; null = a plain entry
    int? Quantity = null // "3*pdq": how many units (only an expense without items; each item has its own)
);

public static partial class QuickEntryParser
{
    // Filler words around the amount ("15 reais", "15 conto")
    private static readonly HashSet<string> Fillers = ["reais", "real", "conto", "contos", "pila", "pilas", "r$"];

    private record Token(string Raw, string Norm);

    private record Match<T>(int Start, int Length, int Chars, T Value);

    private abstract record Hit;
    private sealed record CategoryHit(QuickCategory Value) : Hit;
    private sealed record TagHit(QuickTag Value) : Hit;

    // Comparable text: no accents, lower case, single spaces ("Pão  de Queijo" = "pao de queijo")
    public static string Normalize(string text)
    {
        var decomposed = text.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(c);
            }
        }
        return Spaces().Replace(builder.ToString().ToLowerInvariant(), " ").Trim();
    }

    private static List<Token> Tokenize(string text) =>
        Spaces().Split(text).Where(t => t.Length > 0).Select(t => new Token(t, Normalize(t))).ToList();

    // A phrase (name or alias) that appears whole and in a row in the tokens; the longest wins.
    // "pao de queijo 7" finds Pão de queijo; "pao de 7 queijo" doesn't
    private static Match<T>? FindPhrase<T>(List<Token> tokens, IEnumerable<(string Phrase, T Value)> candidates)
    {
        Match<T>? best = null;
        foreach (var (phrase, value) in candidates)
        {
            var words = Normalize(phrase).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0 || words.Length > tokens.Count)
            {
                continue;
            }

            var chars = string.Join(" ", words).Length;
            for (var start = 0; start + words.Length <= tokens.Count; start++)
            {
                if (words.Select((w, i) => tokens[start + i].Norm == w).All(x => x))
                {
                    if (best == null || words.Length > best.Length || (words.Length == best.Length && chars > best.Chars))
                    {
                        best = new Match<T>(start, words.Length, chars, value);
                    }
                    break;
                }
            }
        }
        return best;
    }

    private static List<Token> Remove(List<Token> tokens, int start, int length) =>
        [.. tokens.Take(start), .. tokens.Skip(start + length)];

    // Category and tag written in the text ("5 coca delivery": Coca and Delivery). The longest phrase between the two
    // wins first (a tag's alias doesn't eat half of a category's name); then the other kind in what is left
    private static (QuickCategory? Category, QuickTag? Tag, List<Token> Tokens) FindCategoryAndTag(
        List<Token> tokens, IReadOnlyList<QuickCategory> categories, IReadOnlyList<QuickTag> tags)
    {
        var categoryPhrases = categories
            .SelectMany(c => c.Aliases.Prepend(c.Name).Select(p => (p, (Hit)new CategoryHit(c))))
            .ToList();
        var tagPhrases = tags
            .SelectMany(t => t.Aliases.Prepend(t.Name).Select(p => (p, (Hit)new TagHit(t))))
            .ToList();

        QuickCategory? category = null;
        QuickTag? tag = null;
        void Take(Match<Hit>? hit)
        {
            if (hit == null)
            {
                return;
            }
            tokens = Remove(tokens, hit.Start, hit.Length);
            if (hit.Value is CategoryHit c)
            {
                category = c.Value;
            }
            else if (hit.Value is TagHit t)
            {
                tag = t.Value;
            }
        }

        var first = FindPhrase(tokens, categoryPhrases.Concat(tagPhrases));
        Take(first);
        if (first != null)
        {
            Take(FindPhrase(tokens, first.Value is CategoryHit ? tagPhrases : categoryPhrases));
        }
        return (category, tag, tokens);
    }

    // "7", "7,5", "7,50", "7.50", "1.234,56", "r$7" -> 7.50 etc.
    public static decimal? ParseAmount(string text)
    {
        var t = text.ToLowerInvariant();
        if (t.StartsWith("r$"))
        {
            t = t[2..];
        }

        var match = BrazilianAmount().Match(t);
        if (match.Success)
        {
            var reais = decimal.Parse(match.Groups[1].Value.Replace(".", ""), CultureInfo.InvariantCulture);
            var cents = match.Groups[2].Success ? int.Parse(match.Groups[2].Value.PadRight(2, '0')) : 0;
            return reais + cents / 100m;
        }

        match = DotAmount().Match(t);
        if (match.Success)
        {
            return decimal.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture)
                   + int.Parse(match.Groups[2].Value.PadRight(2, '0')) / 100m;
        }
        return null;
    }

    // "hoje", "ontem", "anteontem", "15/03", "15/03/2026"
    private static DateOnly? ParseDateWord(string word, DateOnly today)
    {
        switch (word)
        {
            case "hoje": return today;
            case "ontem": return today.AddDays(-1);
            case "anteontem": return today.AddDays(-2);
        }

        var match = DayMonth().Match(word);
        if (!match.Success)
        {
            return null;
        }

        var day = int.Parse(match.Groups[1].Value);
        var month = int.Parse(match.Groups[2].Value);
        var year = match.Groups[3].Success ? int.Parse(match.Groups[3].Value) : today.Year;
        if (month is < 1 or > 12 || year is < 1 or > 9999 || day < 1 || day > DateTime.DaysInMonth(year, month))
        {
            return null;
        }
        return new DateOnly(year, month, day);
    }

    // One item: amount, category and tag (name or alias); the rest is the item's description, in any order.
    // Item category: the one written in it, else the tag's default (the one before the "=" comes later, in Parse)
    private static QuickItem ParseItem(string text, IReadOnlyList<QuickCategory> categories, IReadOnlyList<QuickTag> tags)
    {
        var (quantity, withoutQuantity) = TakeQuantity(text);
        text = withoutQuantity;
        var (category, tag, tokens) = FindCategoryAndTag(
            Tokenize(text), categories.Where(c => c.Type == CategoryType.Expense).ToList(), tags);

        decimal? amount = null;
        var rest = new List<Token>();
        foreach (var token in tokens)
        {
            if (amount == null && ParseAmount(token.Norm) is { } parsed)
            {
                amount = parsed;
                continue;
            }
            if (!Fillers.Contains(token.Norm))
            {
                rest.Add(token);
            }
        }

        return new QuickItem(
            category?.Id ?? tag?.DefaultCategoryId, tag?.Id, amount, string.Join(" ", rest.Select(t => t.Raw)), quantity);
    }

    // "3*pdq" (or "3 * pdq", "3×pdq"): how many units, 1 to 999. Taken out of the text before the rest is read
    private static (int? Quantity, string Text) TakeQuantity(string text)
    {
        var match = QuantityMark().Match(text);
        return match.Success
            ? (int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture),
                text[..match.Index] + " " + text[(match.Index + match.Length)..])
            : (null, text);
    }

    // "15 comida picpay = 10 monster + 5 pdq": before the "=", the entry (total, account, date, description); after it,
    // the items separated by "+". Without a total, the items' sum counts. A category written before the "=" becomes the
    // description and counts for the items without their own ("10 bebidas picpay = 5 coca + 5 monster": both items in
    // Bebidas, described "coca" and "monster"). With tags, the item's category is the one written in it, else the tag's
    // default, else the one before the "=" ("15 comida picpay = 10 monster + 5 pdq": Monster in Bebidas)
    public static QuickParse Parse(
        string text,
        IReadOnlyList<QuickCategory> categories,
        IReadOnlyList<QuickAccount> accounts,
        DateOnly today,
        IReadOnlyList<QuickTag>? tags = null)
    {
        tags ??= [];
        var split = text.IndexOf('=');
        if (split < 0)
        {
            return ParseSingle(text, categories, accounts, tags, today).Parse;
        }

        var (head, headRest) = ParseSingle(text[..split], categories, accounts, tags, today);
        var headCategory = categories.FirstOrDefault(c => c.Id == head.CategoryId);
        var inherited = headCategory?.Type == CategoryType.Expense ? headCategory.Id : (Guid?)null;
        var items = text[(split + 1)..]
            .Split('+')
            .Select(part => part.Trim())
            .Where(part => part.Length > 0)
            .Select(part => ParseItem(part, categories, tags))
            .Select(item => item.CategoryId == null ? item with { CategoryId = inherited } : item)
            .ToList();
        var itemsTotal = items.All(i => i.Amount != null) ? items.Sum(i => i.Amount!.Value) : (decimal?)null;

        // "5,75 pdq picpay = 3*pdq": a single item with only a quantity (no amount) is how many of the entry, not a
        // mixed purchase. The item's tag counts when the entry has none ("5,75 lanche picpay = 3*pdq")
        if (items is [{ Amount: null, Quantity: not null } only] && head.Type != CategoryType.Income)
        {
            var tagId = only.TagId ?? head.TagId;
            var tag = tags.FirstOrDefault(t => t.Id == tagId);
            var categoryId = head.CategoryId ?? only.CategoryId;
            var description = headRest.Length > 0 ? headRest
                : only.Description.Length > 0 ? only.Description
                : tag?.Name ?? categories.FirstOrDefault(c => c.Id == categoryId)?.Name ?? "";
            return new QuickParse(
                CategoryType.Expense, head.Amount, categoryId, tagId, head.AccountId, head.Date, description, null,
                only.Quantity);
        }

        return new QuickParse(
            CategoryType.Expense,
            head.Amount ?? (items.Count > 0 ? itemsTotal : null),
            null,
            null,
            head.AccountId,
            head.Date,
            head.Description.Length > 0 ? head.Description : headCategory?.Name ?? "",
            items);
    }

    // The entry, and what was left of the text as the description (before the fallback to the tag's or category's name)
    private static (QuickParse Parse, string RestText) ParseSingle(
        string text,
        IReadOnlyList<QuickCategory> categories,
        IReadOnlyList<QuickAccount> accounts,
        IReadOnlyList<QuickTag> tags,
        DateOnly today)
    {
        var (quantity, withoutQuantity) = TakeQuantity(text);
        text = withoutQuantity;

        // Category and tag: name or alias, whole and in a row; the longest wins
        var (category, foundTag, tokens) = FindCategoryAndTag(Tokenize(text), categories, tags);
        // A tag is only for expenses: with an income category written, it doesn't count
        var tag = category != null && category.Type != CategoryType.Expense ? null : foundTag;

        // Account: by its name, the same way
        var account = FindPhrase(tokens, accounts.Select(a => (a.Name, a)));
        if (account != null)
        {
            tokens = Remove(tokens, account.Start, account.Length);
        }

        // Date and amount: the first of each
        DateOnly? date = null;
        decimal? amount = null;
        var rest = new List<Token>();
        foreach (var token in tokens)
        {
            if (date == null && ParseDateWord(token.Norm, today) is { } parsedDate)
            {
                date = parsedDate;
                continue;
            }
            if (amount == null && ParseAmount(token.Norm) is { } parsedAmount)
            {
                amount = parsedAmount;
                continue;
            }
            if (!Fillers.Contains(token.Norm))
            {
                rest.Add(token);
            }
        }

        // What is left is the description; with nothing left, the tag's name or the category's ("pdq 7" -> "Pão de queijo")
        var restText = string.Join(" ", rest.Select(t => t.Raw));
        var description = restText.Length > 0 ? restText : tag?.Name ?? category?.Name ?? "";
        var type = category?.Type ?? (tag != null ? CategoryType.Expense : null);

        return (new QuickParse(
            type,
            amount,
            // The written one wins; without it, the tag's default ("5 coca" -> Bebidas, "5 coca delivery" -> Delivery)
            category?.Id ?? tag?.DefaultCategoryId,
            tag?.Id,
            account?.Value.Id,
            date,
            description,
            null,
            // A quantity is for what was bought: not on an income
            type == CategoryType.Income ? null : quantity), restText);
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"(^|\s)([1-9]\d{0,2})\s*[*×]\s*")]
    private static partial Regex QuantityMark();

    [GeneratedRegex(@"^(\d{1,3}(?:\.\d{3})+|\d+)(?:,(\d{1,2}))?$")]
    private static partial Regex BrazilianAmount();

    [GeneratedRegex(@"^(\d+)\.(\d{1,2})$")]
    private static partial Regex DotAmount();

    [GeneratedRegex(@"^(\d{1,2})/(\d{1,2})(?:/(\d{4}))?$")]
    private static partial Regex DayMonth();
}
