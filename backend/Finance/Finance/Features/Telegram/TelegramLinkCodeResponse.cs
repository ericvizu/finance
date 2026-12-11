namespace Finance.Features.Telegram;

// Open Url on the phone (or send /start Code to the bot) before ExpiresAt
public record TelegramLinkCodeResponse(string Code, string? Url, DateTime ExpiresAt);
