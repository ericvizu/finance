using Microsoft.Extensions.Options;

namespace Finance.Features.Telegram;

// Runs while the app is up: asks Telegram for new messages (long polling, so no public address is needed) and hands
// each one to TelegramUpdateHandler. Without a bot token it does nothing
public class TelegramBotService : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly TelegramOptions _options;
    private readonly ILogger<TelegramBotService> _logger;

    public TelegramBotService(
        IServiceScopeFactory scopes, IOptions<TelegramOptions> options, ILogger<TelegramBotService> logger)
    {
        _scopes = scopes;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("Telegram off: no Telegram:BotToken configured");
            return;
        }

        _logger.LogInformation("Telegram on: listening to the bot");
        await PollAsync(stoppingToken);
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
