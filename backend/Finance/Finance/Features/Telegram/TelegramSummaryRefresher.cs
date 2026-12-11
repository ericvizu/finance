using Finance.Entities;

namespace Finance.Features.Telegram;

// Writes the user's summary into the pinned message: edits it, or sends and pins a new one when there is none yet
// (or it was deleted in the chat)
public class TelegramSummaryRefresher
{
    private readonly ITelegramBotClient _bot;
    private readonly TelegramSummaryBuilder _builder;
    private readonly ITelegramLinkRepository _repository;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<TelegramSummaryRefresher> _logger;

    public TelegramSummaryRefresher(
        ITelegramBotClient bot,
        TelegramSummaryBuilder builder,
        ITelegramLinkRepository repository,
        TimeProvider timeProvider,
        ILogger<TelegramSummaryRefresher> logger)
    {
        _bot = bot;
        _builder = builder;
        _repository = repository;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    // The summary's text, for /resumo to send it too
    public async Task<string> RefreshAsync(TelegramLink link, CancellationToken ct = default)
    {
        var chatId = link.ChatId ?? throw new InvalidOperationException("Telegram link without a chat.");
        var seenDirtyAt = link.SummaryDirtyAt;

        string text;
        using (TelegramSummaryChangeInterceptor.Suppress())
        {
            text = TelegramSummaryFormatter.Summary(await _builder.BuildAsync(link.UserId));
        }

        var messageId = link.PinnedMessageId;
        if (messageId is not { } current || !await _bot.EditMessageAsync(chatId, current, text, ct: ct))
        {
            messageId = await _bot.SendMessageAsync(chatId, text, ct: ct);
            try
            {
                await _bot.PinMessageAsync(chatId, messageId.Value, ct);
            }
            catch (TelegramApiException e)
            {
                _logger.LogWarning("Telegram: could not pin the summary ({Error})", e.Message);
            }
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        await _repository.MarkSentAsync(link.Id, messageId.Value, now, seenDirtyAt);
        link.PinnedMessageId = messageId;
        link.SummarySentAt = now;
        return text;
    }
}
