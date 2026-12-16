using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Features.Invoices;
using Finance.Features.RecurringExpenses;
using Finance.Features.RecurringTransfers;
using Finance.Features.Summary;
using Finance.Features.Tags;
using Finance.Shared;

namespace Finance.Features.Telegram;

// Gathers the summary from the same services as the app's screens, for the current month in Brasília
public class TelegramSummaryBuilder
{
    private readonly ISummaryService _summaryService;
    private readonly IInvoiceService _invoiceService;
    private readonly IAccountService _accountService;
    private readonly IRecurringExpenseService _recurringExpenseService;
    private readonly IRecurringTransferService _recurringTransferService;
    private readonly ITagService _tagService;
    private readonly TimeProvider _timeProvider;

    public TelegramSummaryBuilder(
        ISummaryService summaryService,
        IInvoiceService invoiceService,
        IAccountService accountService,
        IRecurringExpenseService recurringExpenseService,
        IRecurringTransferService recurringTransferService,
        ITagService tagService,
        TimeProvider timeProvider)
    {
        _summaryService = summaryService;
        _invoiceService = invoiceService;
        _accountService = accountService;
        _recurringExpenseService = recurringExpenseService;
        _recurringTransferService = recurringTransferService;
        _tagService = tagService;
        _timeProvider = timeProvider;
    }

    public async Task<TelegramSummary> BuildAsync(Guid userId)
    {
        var today = BrasiliaClock.Today(_timeProvider);

        // What opening the app does: this month's fixed incomes, transfers and expenses, and the cards' invoices
        await _recurringTransferService.GenerateAsync(userId); // generates the recurring incomes first
        await _recurringExpenseService.GenerateAsync(userId);
        await _invoiceService.GenerateAsync(userId);

        var month = await _summaryService.GetMonthlyAsync(userId, today.Year, today.Month);

        var upcoming = (await _recurringExpenseService.GetAllAsync(userId))
            .Where(r => r.IsActive && r.StartMonth <= today && DayIn(today, r.DayOfMonth) > today.Day)
            .OrderBy(r => r.DayOfMonth)
            .Select(r => new TelegramFixedExpense(DayIn(today, r.DayOfMonth), r.Description, r.Amount))
            .ToList();

        var accounts = (await _accountService.GetAllByUserIdAsync(userId)).ToList();
        var invoices = await _invoiceService.GetAllAsync(userId, null);
        var cards = accounts
            .Where(a => a.Type == AccountType.CreditCard)
            .OrderBy(a => a.Name)
            .Select(a => Card(a, invoices.Where(i => i.AccountId == a.Id).ToList()))
            .Where(c => c != null)
            .Select(c => c!)
            .ToList();

        var balances = new List<TelegramAccountBalance>();
        foreach (var account in accounts.Where(a => a.Type is AccountType.Bank or AccountType.Cash).OrderBy(a => a.Name))
        {
            var balance = await _accountService.GetBalanceAsync(account.Id, userId);
            balances.Add(new TelegramAccountBalance(account.Name, balance?.Balance ?? account.InitialBalance));
        }

        return new TelegramSummary(
            today.Year, today.Month, BrasiliaClock.Now(_timeProvider),
            month.TotalIncome, month.TotalExpense, month.Remaining,
            upcoming, cards, balances);
    }

    public async Task<TelegramMonthCategories> BuildMonthCategoriesAsync(Guid userId)
    {
        var today = BrasiliaClock.Today(_timeProvider);
        var month = await _summaryService.GetMonthlyAsync(userId, today.Year, today.Month);
        var groups = month.ExpenseGroups
            .Where(g => g.Total != 0)
            .Select(g => new TelegramAmountLine(g.Name ?? "Sem categoria", g.Total, g.Count))
            .ToList();
        return new TelegramMonthCategories(today.Year, today.Month, month.TotalExpense, groups);
    }

    public async Task<TelegramMonthTags> BuildMonthTagsAsync(Guid userId)
    {
        var today = BrasiliaClock.Today(_timeProvider);
        var first = new DateOnly(today.Year, today.Month, 1);
        var names = (await _tagService.GetAllByUserIdAsync(userId)).ToDictionary(t => t.Id, t => t.Name);
        var tags = (await _tagService.GetTotalsAsync(userId, first, first.AddMonths(1).AddDays(-1)))
            .Where(t => t.Count > 0 && names.ContainsKey(t.TagId))
            .OrderByDescending(t => t.Amount)
            .Select(t => new TelegramAmountLine(names[t.TagId], t.Amount, t.Count, t.Units))
            .ToList();
        return new TelegramMonthTags(today.Year, today.Month, tags);
    }

    // The open invoice (the one receiving purchases today) and the latest closed one with something left to pay
    private static TelegramCardInvoice? Card(AccountResponse card, IReadOnlyList<InvoiceResponse> invoices)
    {
        var open = invoices.Where(i => i.Status == InvoiceStatus.Open).MinBy(i => i.ClosingDate);
        var closed = invoices.Where(i => i.Status == InvoiceStatus.Closed && i.Remaining > 0).MinBy(i => i.DueDate);
        if (open == null && closed == null)
        {
            return null;
        }

        return new TelegramCardInvoice(
            card.Name, open?.Total ?? 0, open?.DueDate, closed?.Remaining ?? 0, closed?.DueDate, open?.ClosingDate);
    }

    // The day a fixed expense falls on this month (31 in a 30-day month is the 30th)
    private static int DayIn(DateOnly month, int dayOfMonth) =>
        Math.Min(dayOfMonth, DateTime.DaysInMonth(month.Year, month.Month));
}
