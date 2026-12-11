using System.Collections.Concurrent;
using System.Security.Cryptography;
using Finance.Features.QuickEntry;

namespace Finance.Features.Telegram;

// Entries the bot showed with Salvar/Cancelar and that wait for the tap. In memory: a restart forgets them, and the
// tap then answers that the entry expired (send it again). Kept for a day at most
public class TelegramPendingEntries
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(24);

    private readonly ConcurrentDictionary<string, Pending> _entries = new();
    private readonly ConcurrentDictionary<long, Awaiting> _awaiting = new();
    private readonly TimeProvider _timeProvider;

    public TelegramPendingEntries(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
    }

    public record Pending(Guid UserId, long ChatId, QuickEntryPreview Preview, DateTime CreatedAt);

    // A shortcut without amount that was tapped: the chat's next message, if it's an amount, completes it
    public record Awaiting(Guid UserId, Guid ShortcutId, DateTime CreatedAt);

    public void AwaitAmount(long chatId, Guid userId, Guid shortcutId) =>
        _awaiting[chatId] = new Awaiting(userId, shortcutId, _timeProvider.GetUtcNow().UtcDateTime);

    // The shortcut waiting for an amount in this chat, once (any next message ends the wait)
    public Awaiting? TakeAwaiting(long chatId)
    {
        if (!_awaiting.TryRemove(chatId, out var awaiting))
        {
            return null;
        }
        return _timeProvider.GetUtcNow().UtcDateTime - awaiting.CreatedAt > Lifetime ? null : awaiting;
    }

    // The id that goes in the buttons' data (Telegram allows 64 bytes there)
    public string Add(Guid userId, long chatId, QuickEntryPreview preview)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        foreach (var (key, old) in _entries)
        {
            if (now - old.CreatedAt > Lifetime)
            {
                _entries.TryRemove(key, out _);
            }
        }

        var id = RandomNumberGenerator.GetHexString(12, lowercase: true);
        _entries[id] = new Pending(userId, chatId, preview, now);
        return id;
    }

    // The entry, once: a second tap (or another chat) finds nothing
    public Pending? Take(string id, long chatId)
    {
        if (!_entries.TryGetValue(id, out var pending) || pending.ChatId != chatId)
        {
            return null;
        }

        _entries.TryRemove(id, out _);
        return _timeProvider.GetUtcNow().UtcDateTime - pending.CreatedAt > Lifetime ? null : pending;
    }
}
