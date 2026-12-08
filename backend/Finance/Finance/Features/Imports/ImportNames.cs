using Finance.Entities;
using Finance.Enums;

namespace Finance.Features.Imports;

// The user's accounts and categories, found by what is written in the file: the name (or a category alias), with
// case, accents and extra spaces not mattering. For a name it doesn't find, suggests the closest one
public sealed class ImportNames
{
    private sealed record Entry(Guid Id, string Name, CategoryType? Type, IReadOnlyList<string> Keys);

    private readonly List<Entry> _accounts;
    private readonly List<Entry> _categories;

    public ImportNames(IEnumerable<Account> accounts, IEnumerable<Category> categories)
    {
        _accounts = accounts
            .Select(a => new Entry(a.Id, a.Name, null, [ImportValueParser.Normalize(a.Name)]))
            .ToList();
        _categories = categories
            .Select(c => new Entry(c.Id, c.Name, c.Type,
                [ImportValueParser.Normalize(c.Name), .. c.Aliases.Select(a => ImportValueParser.Normalize(a.Alias))]))
            .ToList();
    }

    public Guid? FindAccount(string name)
    {
        var key = ImportValueParser.Normalize(name);
        return _accounts.FirstOrDefault(a => a.Keys[0] == key)?.Id;
    }

    // The name of a category comes before an alias of another; OtherType = it only exists for the other type
    public (Guid? Id, bool OtherType) FindCategory(string name, CategoryType type)
    {
        var key = ImportValueParser.Normalize(name);
        var match = _categories.FirstOrDefault(c => c.Type == type && c.Keys[0] == key)
            ?? _categories.FirstOrDefault(c => c.Type == type && c.Keys.Contains(key));
        if (match is not null)
        {
            return (match.Id, false);
        }
        return (null, _categories.Any(c => c.Type != type && c.Keys.Contains(key)));
    }

    public (Guid Id, string Name)? SuggestAccount(string name) => Suggest(_accounts, name);

    public (Guid Id, string Name)? SuggestCategory(string name, CategoryType type) =>
        Suggest(_categories.Where(c => c.Type == type), name);

    // One contains the other ("nubank" in "nubank roxo"), the same start or a few letters apart ("mercdo"); the
    // closest wins
    private static (Guid Id, string Name)? Suggest(IEnumerable<Entry> entries, string name)
    {
        var query = ImportValueParser.Normalize(name);
        if (query.Length == 0)
        {
            return null;
        }

        Entry? best = null;
        var bestScore = double.MaxValue;
        foreach (var entry in entries)
        {
            foreach (var key in entry.Keys.Where(k => k.Length > 0))
            {
                double? score = null;
                if (Math.Min(key.Length, query.Length) >= 3 && (key.Contains(query) || query.Contains(key)))
                {
                    score = Math.Abs(key.Length - query.Length) * 0.1;
                }
                else if (CommonPrefix(key, query) is var prefix && prefix >= 4 && prefix >= Math.Min(key.Length, query.Length) * 0.6)
                {
                    // Same start: diminutives and plurals ("mercadinho" -> "mercado")
                    score = 1 + Math.Abs(key.Length - query.Length) * 0.1;
                }
                else
                {
                    var distance = Levenshtein(query, key);
                    if (distance <= Math.Max(1, Math.Min(query.Length, key.Length) / 3))
                    {
                        score = distance;
                    }
                }
                if (score < bestScore)
                {
                    bestScore = score.Value;
                    best = entry;
                }
            }
        }
        return best is null ? null : (best.Id, best.Name);
    }

    private static int CommonPrefix(string a, string b)
    {
        var i = 0;
        while (i < a.Length && i < b.Length && a[i] == b[i])
        {
            i++;
        }
        return i;
    }

    private static int Levenshtein(string a, string b)
    {
        var previous = Enumerable.Range(0, b.Length + 1).ToArray();
        for (var i = 1; i <= a.Length; i++)
        {
            var current = new int[b.Length + 1];
            current[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                var cost = a[i - 1] == b[j - 1] ? 0 : 1;
                current[j] = Math.Min(Math.Min(current[j - 1] + 1, previous[j] + 1), previous[j - 1] + cost);
            }
            previous = current;
        }
        return previous[b.Length];
    }
}
