using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace Finance.Features.Telegram;

// Talks to https://api.telegram.org/bot<token>/<method>. The token is in the URL, so this HttpClient is registered
// without request logging (see Program.cs): it must never reach the logs
public class TelegramBotClient : ITelegramBotClient
{
    private static readonly JsonSerializerOptions Json = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly HttpClient _http;
    private readonly TelegramOptions _options;

    public TelegramBotClient(HttpClient http, IOptions<TelegramOptions> options)
    {
        _http = http;
        _options = options.Value;
    }

    public async Task<IReadOnlyList<TelegramUpdate>> GetUpdatesAsync(long offset, int timeoutSeconds, CancellationToken ct)
    {
        var result = await CallAsync<List<TelegramUpdate>>(
            "getUpdates",
            new { offset, timeout = timeoutSeconds, allowed_updates = new[] { "message", "callback_query" } },
            ct);
        return result ?? [];
    }

    public async Task<int> SendMessageAsync(long chatId, string html, InlineKeyboardMarkup? buttons = null, CancellationToken ct = default)
    {
        var message = await CallAsync<TelegramMessage>(
            "sendMessage",
            new { chat_id = chatId, text = TelegramSummaryFormatter.Fit(html), parse_mode = "HTML", reply_markup = buttons },
            ct);
        return message?.MessageId ?? 0;
    }

    public async Task<bool> EditMessageAsync(long chatId, int messageId, string html, InlineKeyboardMarkup? buttons = null, CancellationToken ct = default)
    {
        try
        {
            await CallAsync<JsonElement>(
                "editMessageText",
                new { chat_id = chatId, message_id = messageId, text = TelegramSummaryFormatter.Fit(html), parse_mode = "HTML", reply_markup = buttons },
                ct);
            return true;
        }
        catch (TelegramApiException e) when (e.Message.Contains("message is not modified"))
        {
            return true; // same text: nothing to change
        }
        catch (TelegramApiException e) when (e.Message.Contains("message to edit not found")
                                             || e.Message.Contains("message can't be edited"))
        {
            return false;
        }
    }

    public async Task PinMessageAsync(long chatId, int messageId, CancellationToken ct = default)
    {
        await CallAsync<JsonElement>(
            "pinChatMessage", new { chat_id = chatId, message_id = messageId, disable_notification = true }, ct);
    }

    public async Task SetCommandsAsync(
        IReadOnlyList<(string Command, string Description)> commands, CancellationToken ct = default)
    {
        await CallAsync<JsonElement>(
            "setMyCommands",
            new { commands = commands.Select(c => new { command = c.Command, description = c.Description }) },
            ct);
    }

    public async Task AnswerCallbackAsync(string callbackId, string? text = null, CancellationToken ct = default)
    {
        await CallAsync<JsonElement>("answerCallbackQuery", new { callback_query_id = callbackId, text }, ct);
    }

    private async Task<T?> CallAsync<T>(string method, object body, CancellationToken ct)
    {
        if (!_options.Enabled)
        {
            throw new InvalidOperationException("Telegram is not configured (Telegram:BotToken).");
        }

        // "./" first: the token has a colon (123:ABC), and "bot123:ABC/..." alone would read as a URI scheme
        using var response = await _http.PostAsJsonAsync($"./bot{_options.BotToken}/{method}", body, Json, ct);
        var result = await response.Content.ReadFromJsonAsync<TelegramResponse<T>>(Json, ct);
        if (result is not { Ok: true })
        {
            // Telegram's description only (never the URL, which has the token)
            throw new TelegramApiException($"{method}: {result?.Description ?? response.StatusCode.ToString()}");
        }

        return result.Result;
    }
}

public class TelegramApiException(string message) : Exception(message);
