namespace Finance.Features.Telegram;

// Calls to the Telegram Bot API. Texts are HTML (escape what comes from the user)
public interface ITelegramBotClient
{
    // New messages after offset, waiting up to timeoutSeconds for one to arrive
    Task<IReadOnlyList<TelegramUpdate>> GetUpdatesAsync(long offset, int timeoutSeconds, CancellationToken ct);

    // The id of the sent message
    Task<int> SendMessageAsync(long chatId, string html, InlineKeyboardMarkup? buttons = null, CancellationToken ct = default);

    // False when the message no longer exists (deleted in the chat): send a new one
    Task<bool> EditMessageAsync(long chatId, int messageId, string html, InlineKeyboardMarkup? buttons = null, CancellationToken ct = default);

    Task PinMessageAsync(long chatId, int messageId, CancellationToken ct = default);

    // The commands Telegram suggests when the user types "/"
    Task SetCommandsAsync(IReadOnlyList<(string Command, string Description)> commands, CancellationToken ct = default);

    // Ends the "loading" of a tapped button, optionally with a short notice
    Task AnswerCallbackAsync(string callbackId, string? text = null, CancellationToken ct = default);
}
