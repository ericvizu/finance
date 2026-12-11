namespace Finance.Features.Telegram;

public record TelegramStatusResponse(
    bool Enabled, // false: no bot token configured on the server
    string? BotUsername,
    bool Linked,
    DateTime? LinkedAt,
    DateTime? SummarySentAt // last time the pinned summary was sent or refreshed
);
