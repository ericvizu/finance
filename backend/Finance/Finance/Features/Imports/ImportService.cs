using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Features.Categories;

namespace Finance.Features.Imports;

// Batch entry from the template (.csv or .xlsx): the preview shows how each row will come in, nothing is saved
public class ImportService : IImportService
{
    private readonly IAccountRepository _accountRepository;
    private readonly ICategoryRepository _categoryRepository;

    public ImportService(IAccountRepository accountRepository, ICategoryRepository categoryRepository)
    {
        _accountRepository = accountRepository;
        _categoryRepository = categoryRepository;
    }

    public async Task<ImportPreviewResponse> PreviewAsync(Guid userId, Stream file, string fileName)
    {
        var raw = ImportFileReader.Read(file, fileName);
        var names = new ImportNames(
            await _accountRepository.GetAllByUserIdAsync(userId),
            await _categoryRepository.GetAllByUserIdAsync(userId));

        var rows = new List<ImportPreviewRowResponse>();
        var unknownAccounts = new Dictionary<string, (string Name, int Lines)>();
        var unknownCategories = new Dictionary<(string, CategoryType), (string Name, int Lines)>();
        foreach (var r in raw)
        {
            var errors = new List<ImportRowError>();

            var date = ImportValueParser.ParseDate(r.Date);
            if (r.Date.Length == 0)
            {
                errors.Add(ImportRowError.MissingDate);
            }
            else if (date is null)
            {
                errors.Add(ImportRowError.InvalidDate);
            }

            var type = ImportValueParser.ParseType(r.Type);
            if (type is null)
            {
                errors.Add(ImportRowError.InvalidType);
            }

            if (r.Description.Length > 255)
            {
                errors.Add(ImportRowError.DescriptionTooLong);
            }

            var amount = ImportValueParser.ParseAmount(r.Amount);
            if (r.Amount.Length == 0)
            {
                errors.Add(ImportRowError.MissingAmount);
            }
            else if (amount is null or <= 0)
            {
                errors.Add(ImportRowError.InvalidAmount);
            }

            Guid? accountId = null;
            if (r.Account.Length == 0)
            {
                errors.Add(ImportRowError.MissingAccount);
            }
            else
            {
                accountId = names.FindAccount(r.Account);
                if (accountId is null)
                {
                    Count(unknownAccounts, ImportValueParser.Normalize(r.Account), r.Account);
                }
            }

            Guid? categoryId = null;
            if (r.Category.Length > 0 && type is not null)
            {
                var (id, otherType) = names.FindCategory(r.Category, type.Value);
                categoryId = id;
                if (otherType)
                {
                    errors.Add(ImportRowError.CategoryOfOtherType);
                }
                else if (id is null)
                {
                    Count(unknownCategories, (ImportValueParser.Normalize(r.Category), type.Value), r.Category);
                }
            }

            rows.Add(new ImportPreviewRowResponse(r.Line, date, type, r.Description, amount is > 0 ? amount : null,
                r.Account, accountId, r.Category, categoryId, errors));
        }

        var accounts = unknownAccounts.Values
            .Select(u => (u, s: names.SuggestAccount(u.Name)))
            .Select(x => new ImportUnknownNameResponse(x.u.Name, null, x.u.Lines, x.s?.Id, x.s?.Name));
        var categories = unknownCategories
            .Select(kv => (u: kv.Value, type: kv.Key.Item2, s: names.SuggestCategory(kv.Value.Name, kv.Key.Item2)))
            .Select(x => new ImportUnknownNameResponse(x.u.Name, x.type, x.u.Lines, x.s?.Id, x.s?.Name));

        return new ImportPreviewResponse(
            rows,
            Order(accounts),
            Order(categories),
            rows.Count(r => r.Errors.Count == 0 && r.AccountId is not null && (r.CategoryName.Length == 0 || r.CategoryId is not null)),
            rows.Count(r => r.Errors.Count > 0));
    }

    // The first way the name was written is the one shown
    private static void Count<TKey>(Dictionary<TKey, (string Name, int Lines)> names, TKey key, string name)
        where TKey : notnull
    {
        names[key] = names.TryGetValue(key, out var found) ? (found.Name, found.Lines + 1) : (name, 1);
    }

    // The names that appear the most first
    private static List<ImportUnknownNameResponse> Order(IEnumerable<ImportUnknownNameResponse> names) =>
        names.OrderByDescending(n => n.Lines).ThenBy(n => n.Name, StringComparer.OrdinalIgnoreCase).ToList();
}
