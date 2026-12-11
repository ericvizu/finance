using Finance.Data;
using Finance.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Options;

namespace Finance.Features.Telegram;

// After a save that changes money (an entry, an account, a fixed expense...), marks the user's Telegram summary as
// changed: the bot refreshes it a few minutes later. Only linked chats are touched; off without a bot token
public class TelegramSummaryChangeInterceptor : SaveChangesInterceptor
{
    // What the summary shows depends on these
    private static readonly HashSet<Type> Watched =
    [
        typeof(Expense), typeof(Income), typeof(Transfer), typeof(Account), typeof(Installment),
        typeof(RecurringExpense), typeof(RecurringIncome), typeof(Category), typeof(Tag), typeof(Salary), typeof(Payslip)
    ];

    // Set while the bot builds a summary: what it generates on the way (fixed expenses, invoices) isn't a new change
    private static readonly AsyncLocal<bool> Suppressed = new();

    private readonly TelegramOptions _options;
    private HashSet<Guid> _userIds = [];

    public TelegramSummaryChangeInterceptor(IOptions<TelegramOptions> options)
    {
        _options = options.Value;
    }

    public static IDisposable Suppress()
    {
        Suppressed.Value = true;
        return new Restore();
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Collect(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Collect(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        await MarkAsync(eventData.Context, cancellationToken);
        return await base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        MarkAsync(eventData.Context, CancellationToken.None).GetAwaiter().GetResult();
        return base.SavedChanges(eventData, result);
    }

    private void Collect(DbContext? context)
    {
        _userIds = [];
        if (context == null || !_options.Enabled || Suppressed.Value)
        {
            return;
        }

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted
                && Watched.Contains(entry.Metadata.ClrType)
                && entry.Metadata.FindProperty("UserId") != null
                && entry.Property("UserId").CurrentValue is Guid userId)
            {
                _userIds.Add(userId);
            }
        }
    }

    private async Task MarkAsync(DbContext? context, CancellationToken ct)
    {
        if (context is not AppDbContext db || _userIds.Count == 0)
        {
            return;
        }

        var userIds = _userIds.ToList();
        _userIds = [];
        var now = DateTime.UtcNow;
        await db.TelegramLinks
            .Where(l => userIds.Contains(l.UserId) && l.ChatId != null)
            .ExecuteUpdateAsync(s => s.SetProperty(l => l.SummaryDirtyAt, now), ct);
    }

    private sealed class Restore : IDisposable
    {
        public void Dispose() => Suppressed.Value = false;
    }
}
