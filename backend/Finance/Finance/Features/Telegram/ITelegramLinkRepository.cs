using Finance.Entities;

namespace Finance.Features.Telegram;

public interface ITelegramLinkRepository
{
    Task<TelegramLink?> GetByUserIdAsync(Guid userId);
    Task<TelegramLink?> GetByCodeAsync(string code);
    Task<TelegramLink?> GetByChatIdAsync(long chatId);
    // Linked chats whose summary changed before changedBefore, or was last sent before sentBefore (a new day)
    Task<IReadOnlyList<TelegramLink>> GetDueForRefreshAsync(DateTime changedBefore, DateTime sentBefore);
    // The summary was sent: keeps the message to edit next time. The change mark is cleared only if it is still
    // seenDirtyAt (a save during the refresh keeps it, for the next round)
    Task MarkSentAsync(Guid linkId, int pinnedMessageId, DateTime sentAt, DateTime? seenDirtyAt);
    void Add(TelegramLink link);
    Task<bool> SaveChangesAsync();
}
