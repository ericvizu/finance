using Finance.Entities;
using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Features.Categories;
using Finance.Features.Expenses;
using Finance.Features.Incomes;

namespace Finance.Features.Imports;

// Batch entry from the template (.csv or .xlsx): download the template, see how each row will come in (nothing is
// saved) and import the rows, all or none
public class ImportService : IImportService
{
    private readonly IAccountRepository _accountRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IExpenseRepository _expenseRepository;
    private readonly IIncomeRepository _incomeRepository;

    public ImportService(
        IAccountRepository accountRepository,
        ICategoryRepository categoryRepository,
        IExpenseRepository expenseRepository,
        IIncomeRepository incomeRepository)
    {
        _accountRepository = accountRepository;
        _categoryRepository = categoryRepository;
        _expenseRepository = expenseRepository;
        _incomeRepository = incomeRepository;
    }

    public async Task<(byte[] Content, string ContentType, string FileName)> GetTemplateAsync(Guid userId, string format)
    {
        if (format == "csv")
        {
            return (ImportTemplateWriter.Csv(), ImportTemplateWriter.CsvContentType, "modelo-importacao.csv");
        }
        if (format != "xlsx")
        {
            throw new ArgumentException("Format must be csv or xlsx.");
        }

        var accounts = (await _accountRepository.GetAllByUserIdAsync(userId)).ToList();
        var categories = (await _categoryRepository.GetAllByUserIdAsync(userId)).ToList();
        return (ImportTemplateWriter.Xlsx(accounts, categories), ImportTemplateWriter.XlsxContentType, "modelo-importacao.xlsx");
    }

    // Each row becomes an expense or an income, with the rules of creating one by hand (the account is the user's;
    // the category, when there is one, is the user's and of the type of the row). Any invalid row -> 400 naming its
    // line and nothing is saved: the repositories share the same context, so one SaveChanges writes them all
    public async Task<ImportResultResponse> ImportAsync(Guid userId, ImportRequest request)
    {
        var rows = request.Rows ?? [];
        if (rows.Count is < 1 or > ImportFileReader.MaxRows)
        {
            throw new ArgumentException($"Import from 1 to {ImportFileReader.MaxRows} rows.");
        }

        var accounts = (await _accountRepository.GetAllByUserIdAsync(userId)).Select(a => a.Id).ToHashSet();
        var categories = (await _categoryRepository.GetAllByUserIdAsync(userId)).ToDictionary(c => c.Id, c => c.Type);
        var expenses = new List<Expense>();
        var incomes = new List<Income>();
        foreach (var row in rows)
        {
            if (row.Type is null || row.Date is null || row.Amount is null or <= 0 || row.AccountId is null)
            {
                throw new ArgumentException($"Line {row.Line}: type, date, amount greater than zero and account are mandatory.");
            }
            if ((row.Description?.Length ?? 0) > 255)
            {
                throw new ArgumentException($"Line {row.Line}: description cannot exceed 255 characters.");
            }
            if (!accounts.Contains(row.AccountId.Value))
            {
                throw new ArgumentException($"Line {row.Line}: account not found.");
            }
            if (row.CategoryId is { } categoryId)
            {
                if (!categories.TryGetValue(categoryId, out var categoryType))
                {
                    throw new ArgumentException($"Line {row.Line}: category not found.");
                }
                if (categoryType != row.Type)
                {
                    throw new ArgumentException($"Line {row.Line}: the category must be of type {row.Type}.");
                }
            }

            var description = row.Description?.Trim() ?? string.Empty;
            if (row.Type == CategoryType.Expense)
            {
                expenses.Add(new Expense
                {
                    UserId = userId, AccountId = row.AccountId.Value, CategoryId = row.CategoryId,
                    Amount = row.Amount.Value, Date = row.Date.Value, Description = description,
                });
            }
            else
            {
                incomes.Add(new Income
                {
                    UserId = userId, AccountId = row.AccountId.Value, CategoryId = row.CategoryId,
                    Amount = row.Amount.Value, Date = row.Date.Value, Description = description,
                });
            }
        }

        expenses.ForEach(_expenseRepository.Add);
        incomes.ForEach(_incomeRepository.Add);
        await _expenseRepository.SaveChangesAsync();
        return new ImportResultResponse(expenses.Count, incomes.Count, expenses.Sum(e => e.Amount), incomes.Sum(i => i.Amount));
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
