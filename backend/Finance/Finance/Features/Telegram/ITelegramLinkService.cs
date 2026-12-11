namespace Finance.Features.Telegram;

public interface ITelegramLinkService
{
    Task<TelegramStatusResponse> GetStatusAsync(Guid userId);
    Task<TelegramLinkCodeResponse> CreateLinkCodeAsync(Guid userId);
    Task<bool> UnlinkAsync(Guid userId);
    // The bot received "/start <code>" from this chat: true when it is now linked
    Task<bool> LinkChatAsync(string code, long chatId);
    // Refresh the pinned summary on the bot's next round, without waiting
    Task<bool> RequestRefreshAsync(Guid userId);
}
