using Finance.Entities;

namespace Finance.Features.Telegram;

public interface ITelegramLinkRepository
{
    Task<TelegramLink?> GetByUserIdAsync(Guid userId);
    Task<TelegramLink?> GetByCodeAsync(string code);
    Task<TelegramLink?> GetByChatIdAsync(long chatId);
    // Linked chats whose summary changed before this moment (time to refresh)
    Task<IReadOnlyList<TelegramLink>> GetDueForRefreshAsync(DateTime changedBefore);
    void Add(TelegramLink link);
    Task<bool> SaveChangesAsync();
}
