using System.Globalization;
using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Features.Categories;
using Finance.Features.Expenses;
using Finance.Entities;
using Finance.Features.Incomes;
using Finance.Features.Shortcuts;
using Finance.Features.Tags;

namespace Finance.Features.QuickEntry;

// The quick entry on the server (for the Telegram bot): parses with the same rules as the app and saves through the
// same services, so every check of a normal entry applies
public class QuickEntryService : IQuickEntryService
{
    private const int MaxItems = 20; // the same as a mixed purchase in the app
    private const int MaxDescription = 255;

    private readonly ICategoryRepository _categoryRepository;
    private readonly ITagRepository _tagRepository;
    private readonly IAccountRepository _accountRepository;
    private readonly IExpenseService _expenseService;
    private readonly IIncomeService _incomeService;
    private readonly IShortcutRepository _shortcutRepository;

    public QuickEntryService(
        ICategoryRepository categoryRepository,
        ITagRepository tagRepository,
        IAccountRepository accountRepository,
        IExpenseService expenseService,
        IIncomeService incomeService,
        IShortcutRepository shortcutRepository)
    {
        _categoryRepository = categoryRepository;
        _tagRepository = tagRepository;
        _accountRepository = accountRepository;
        _expenseService = expenseService;
        _incomeService = incomeService;
        _shortcutRepository = shortcutRepository;
    }

    // The user's categories, tags and accounts, with the names the bot shows ("Comida › Bebidas" for a subcategory)
    private sealed record Lookup(List<Category> Categories, IReadOnlyList<Tag> Tags, List<Account> Accounts)
    {
        public string? CategoryName(Guid? id)
        {
            var category = Categories.FirstOrDefault(c => c.Id == id);
            if (category == null)
            {
                return null;
            }
            var parent = Categories.FirstOrDefault(c => c.Id == category.ParentId);
            return parent == null ? category.Name : $"{parent.Name} › {category.Name}";
        }

        public string? TagName(Guid? id) => Tags.FirstOrDefault(t => t.Id == id)?.Name;

        public string? AccountName(Guid? id) => Accounts.FirstOrDefault(a => a.Id == id)?.Name;
    }

    private async Task<Lookup> LoadAsync(Guid userId) => new(
        (await _categoryRepository.GetAllByUserIdAsync(userId)).ToList(),
        await _tagRepository.GetAllByUserIdAsync(userId),
        (await _accountRepository.GetAllByUserIdAsync(userId)).ToList());

    public async Task<QuickEntryPreview?> FromShortcutAsync(Guid userId, Guid shortcutId, DateOnly day, decimal? amount = null)
    {
        var shortcut = await _shortcutRepository.GetByIdAsync(shortcutId, userId);
        if (shortcut == null)
        {
            return null;
        }

        var lookup = await LoadAsync(userId);
        var type = shortcut.Type;
        var tagId = type == CategoryType.Expense ? shortcut.TagId : null;
        var total = amount ?? shortcut.Amount;
        // Like the app: the shortcut's description, else the tag's or the category's name, else the shortcut's
        var description = new[] { shortcut.Description, lookup.TagName(tagId), lookup.CategoryName(shortcut.CategoryId), shortcut.Name }
            .First(d => !string.IsNullOrWhiteSpace(d))!;

        return new QuickEntryPreview(
            type, total, shortcut.AccountId, lookup.AccountName(shortcut.AccountId),
            shortcut.CategoryId, lookup.CategoryName(shortcut.CategoryId), tagId, lookup.TagName(tagId),
            day, description, null, Missing(total, shortcut.AccountId, null));
    }

    public async Task<QuickEntryPreview> PreviewAsync(Guid userId, string text, DateOnly today)
    {
        var lookup = await LoadAsync(userId);
        var (categories, tags, accounts) = (lookup.Categories, lookup.Tags, lookup.Accounts);

        var parsed = QuickEntryParser.Parse(
            text,
            categories.Select(c => new QuickCategory(c.Id, c.Name, c.Type, c.Aliases.Select(a => a.Alias).ToList())).ToList(),
            accounts.Select(a => new QuickAccount(a.Id, a.Name)).ToList(),
            today,
            tags.Select(t => new QuickTag(t.Id, t.Name, t.Aliases.Select(a => a.Alias).ToList(), t.DefaultCategoryId)).ToList());

        var CategoryName = lookup.CategoryName;
        var TagName = lookup.TagName;

        var items = parsed.Items?
            .Select(i => new QuickEntryItemPreview(
                i.CategoryId, CategoryName(i.CategoryId), i.TagId, TagName(i.TagId), i.Amount, i.Description, i.Quantity))
            .ToList();

        return new QuickEntryPreview(
            parsed.Type ?? CategoryType.Expense,
            parsed.Amount,
            parsed.AccountId,
            accounts.FirstOrDefault(a => a.Id == parsed.AccountId)?.Name,
            parsed.CategoryId,
            CategoryName(parsed.CategoryId),
            parsed.TagId,
            TagName(parsed.TagId),
            parsed.Date ?? today,
            parsed.Description,
            items,
            Missing(parsed.Amount, parsed.AccountId, items),
            parsed.Quantity);
    }

    public async Task<Guid> SaveAsync(Guid userId, QuickEntryPreview preview)
    {
        if (!preview.Ready)
        {
            throw new ArgumentException("Quick entry not ready: " + string.Join(", ", preview.Missing));
        }

        var description = preview.Description.Length > MaxDescription
            ? preview.Description[..MaxDescription]
            : preview.Description;

        if (preview.Type == CategoryType.Income)
        {
            var income = await _incomeService.CreateAsync(
                new CreateIncomeRequest(preview.AccountId, preview.Amount, preview.Date, description, preview.CategoryId),
                userId);
            return income.Id;
        }

        var items = preview.Items?
            .Select(i => new ExpenseItemRequest(i.CategoryId, i.Amount, NullIfEmpty(i.Description), i.TagId, i.Quantity))
            .ToList();
        var expense = await _expenseService.CreateAsync(
            new CreateExpenseRequest(
                preview.AccountId,
                preview.Amount,
                preview.Date,
                description,
                items == null ? preview.CategoryId : null,
                items,
                items == null ? preview.TagId : null,
                items == null ? preview.Quantity : null),
            userId);
        return expense.Id;
    }

    // What keeps the entry from being saved, said the way the bot shows it
    public static IReadOnlyList<string> Missing(decimal? amount, Guid? accountId, IReadOnlyList<QuickEntryItemPreview>? items)
    {
        var missing = new List<string>();
        if (amount is null or <= 0)
        {
            missing.Add("o valor");
        }
        if (accountId == null)
        {
            missing.Add("a conta (escreva o nome dela, ex.: picpay)");
        }

        if (items != null)
        {
            if (items.Count is < 2 or > MaxItems)
            {
                missing.Add($"uma compra mista tem de 2 a {MaxItems} itens");
            }
            if (items.Any(i => i.Amount is null or <= 0))
            {
                missing.Add("o valor de cada item");
            }
            if (items.Any(i => i.CategoryId == null))
            {
                missing.Add("a categoria de cada item");
            }
            if (amount is > 0 && items.All(i => i.Amount is > 0) && items.Sum(i => i.Amount!.Value) != amount)
            {
                missing.Add($"os itens somam {Money(items.Sum(i => i.Amount!.Value))}, mas o total é {Money(amount.Value)}");
            }
        }
        return missing;
    }

    private static string Money(decimal value) =>
        "R$ " + value.ToString("#,##0.00", CultureInfo.InvariantCulture).Replace(",", "#").Replace(".", ",").Replace("#", ".");

    private static string? NullIfEmpty(string text) => text.Length == 0 ? null : text;
}
