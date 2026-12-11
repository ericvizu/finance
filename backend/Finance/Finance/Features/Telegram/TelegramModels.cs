using System.Text.Json.Serialization;

namespace Finance.Features.Telegram;

// The parts of the Telegram Bot API the app uses (https://core.telegram.org/bots/api), in snake_case JSON

public record TelegramResponse<T>(
    [property: JsonPropertyName("ok")] bool Ok,
    [property: JsonPropertyName("result")] T? Result,
    [property: JsonPropertyName("description")] string? Description = null
);

public record TelegramUpdate(
    [property: JsonPropertyName("update_id")] long UpdateId,
    [property: JsonPropertyName("message")] TelegramMessage? Message = null,
    [property: JsonPropertyName("callback_query")] TelegramCallbackQuery? CallbackQuery = null
);

public record TelegramMessage(
    [property: JsonPropertyName("message_id")] int MessageId,
    [property: JsonPropertyName("chat")] TelegramChat Chat,
    // Unix seconds: when it was sent (with the PC off it may be read hours later)
    [property: JsonPropertyName("date")] long Date,
    [property: JsonPropertyName("text")] string? Text = null
);

public record TelegramChat(
    [property: JsonPropertyName("id")] long Id,
    [property: JsonPropertyName("type")] string? Type = null
);

public record TelegramCallbackQuery(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("message")] TelegramMessage? Message = null,
    [property: JsonPropertyName("data")] string? Data = null
);

// Buttons under a message; each button sends its CallbackData back when tapped
public record InlineKeyboardMarkup(
    [property: JsonPropertyName("inline_keyboard")] IReadOnlyList<IReadOnlyList<InlineKeyboardButton>> InlineKeyboard
);

public record InlineKeyboardButton(
    [property: JsonPropertyName("text")] string Text,
    [property: JsonPropertyName("callback_data")] string CallbackData
);
