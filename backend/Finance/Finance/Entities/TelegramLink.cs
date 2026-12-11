namespace Finance.Entities;

// The user's Telegram chat, where the bot keeps the month's summary pinned. One per user. Linking: the app makes a
// one-time code, the user opens t.me/<bot>?start=<code> and the bot ties that chat to the user
public class TelegramLink
{
    public Guid Id { get; set; } // PK

    public Guid UserId { get; set; } // FK from User, unique
    public User User { get; set; } = null!;

    // Null until the chat is linked
    public long? ChatId { get; set; }
    public DateTime? LinkedAt { get; set; }

    // One-time link code and until when it works
    public string? LinkCode { get; set; }
    public DateTime? LinkCodeExpiresAt { get; set; }

    // The pinned summary message the bot edits; null until the first one is sent
    public int? PinnedMessageId { get; set; }

    // Something changed since the last summary: the bot refreshes it a few minutes after this (several entries in a row
    // become one refresh). Null when the summary is up to date
    public DateTime? SummaryDirtyAt { get; set; }
    public DateTime? SummarySentAt { get; set; }

    public DateTime CreatedAt { get; set; }
}
