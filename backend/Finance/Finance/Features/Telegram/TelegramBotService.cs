using Finance.Shared;
using Microsoft.Extensions.Options;

namespace Finance.Features.Telegram;

// Runs while the app is up: asks Telegram for new messages (long polling, so no public address is needed) and hands
// each one to TelegramUpdateHandler. Without a bot token it does nothing
public class TelegramBotService : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly TelegramOptions _options;
    private readonly ILogger<TelegramBotService> _logger;
    private readonly TimeProvider _timeProvider;

    // A user whose refresh failed (bot blocked, Telegram down) waits RefreshDelayMinutes before the next try; the
    // summary stays due, since nothing marked it as sent
    private readonly Dictionary<Guid, DateTime> _retryAfter = [];

    public TelegramBotService(
        IServiceScopeFactory scopes,
        IOptions<TelegramOptions> options,
        ILogger<TelegramBotService> logger,
        TimeProvider timeProvider)
    {
        _scopes = scopes;
        _options = options.Value;
        _logger = logger;
        _timeProvider = timeProvider;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("Telegram off: no Telegram:BotToken configured");
            return;
        }

        _logger.LogInformation("Telegram on: listening to the bot");
        await SetCommandsAsync(stoppingToken);
        await Task.WhenAll(PollAsync(stoppingToken), RefreshLoopAsync(stoppingToken));
    }

    private async Task SetCommandsAsync(CancellationToken ct)
    {
        try
        {
            using var scope = _scopes.CreateScope();
            await scope.ServiceProvider.GetRequiredService<ITelegramBotClient>()
                .SetCommandsAsync(TelegramUpdateHandler.Commands, ct);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            _logger.LogWarning("Telegram: could not set the bot's commands ({Error})", e.Message);
        }
    }

    // Every few seconds: the summaries that changed more than RefreshDelayMinutes ago (so several entries in a row
    // become one refresh), and once a day the rest (what depends on the date: fixed expenses ahead, invoices)
    private async Task RefreshLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            await Delay(TimeSpan.FromSeconds(15), ct);
            if (ct.IsCancellationRequested)
            {
                break;
            }

            try
            {
                await RefreshDueAsync(ct);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                _logger.LogWarning("Telegram: refresh round failed ({Error})", e.Message);
            }
        }
    }

    private async Task RefreshDueAsync(CancellationToken ct)
    {
        var utcNow = _timeProvider.GetUtcNow().UtcDateTime;
        var startOfDay = utcNow - BrasiliaClock.Now(_timeProvider).TimeOfDay; // midnight in Brasília, in UTC

        IReadOnlyList<Guid> due;
        using (var scope = _scopes.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<ITelegramLinkRepository>();
            due = (await repository.GetDueForRefreshAsync(utcNow.AddMinutes(-_options.RefreshDelayMinutes), startOfDay))
                .Select(l => l.UserId)
                .Where(userId => !_retryAfter.TryGetValue(userId, out var after) || after <= utcNow)
                .ToList();
        }

        foreach (var userId in due)
        {
            // One scope per user: a failure leaves no half-tracked state for the next one
            using var scope = _scopes.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<ITelegramLinkRepository>();
            var link = await repository.GetByUserIdAsync(userId);
            if (link?.ChatId == null)
            {
                continue;
            }

            try
            {
                await scope.ServiceProvider.GetRequiredService<TelegramSummaryRefresher>().RefreshAsync(link, ct);
                _retryAfter.Remove(userId);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                _logger.LogWarning("Telegram: could not refresh a summary ({Error}); trying again in {Minutes} min",
                    e.Message, _options.RefreshDelayMinutes);
                _retryAfter[userId] = utcNow.AddMinutes(_options.RefreshDelayMinutes);
            }
        }
    }

    private async Task PollAsync(CancellationToken ct)
    {
        long offset = 0;
        while (!ct.IsCancellationRequested)
        {
            try
            {
                IReadOnlyList<TelegramUpdate> updates;
                using (var scope = _scopes.CreateScope())
                {
                    var bot = scope.ServiceProvider.GetRequiredService<ITelegramBotClient>();
                    updates = await bot.GetUpdatesAsync(offset, _options.PollTimeoutSeconds, ct);
                }

                foreach (var update in updates)
                {
                    // Confirmed even if handling fails: a message that breaks the handler isn't retried forever
                    offset = update.UpdateId + 1;
                    await HandleAsync(update, ct);
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                break;
            }
            catch (Exception e)
            {
                // e.Message only: no URL (it has the token)
                _logger.LogWarning("Telegram: could not read new messages ({Error}); trying again", e.Message);
                await Delay(TimeSpan.FromSeconds(10), ct);
            }
        }
    }

    private async Task HandleAsync(TelegramUpdate update, CancellationToken ct)
    {
        try
        {
            using var scope = _scopes.CreateScope();
            await scope.ServiceProvider.GetRequiredService<TelegramUpdateHandler>().HandleAsync(update, ct);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            _logger.LogWarning("Telegram: message {UpdateId} failed ({Error})", update.UpdateId, e.Message);
        }
    }

    private static async Task Delay(TimeSpan time, CancellationToken ct)
    {
        try
        {
            await Task.Delay(time, ct);
        }
        catch (OperationCanceledException)
        {
        }
    }
}
