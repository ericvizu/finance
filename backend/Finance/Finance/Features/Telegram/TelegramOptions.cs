namespace Finance.Features.Telegram;

// "Telegram" section of the configuration (user-secrets in dev, .env in Docker). Without BotToken the app works as
// usual and only doesn't talk to Telegram
public class TelegramOptions
{
    public const string Section = "Telegram";

    // From @BotFather; never in git
    public string? BotToken { get; set; }

    // The bot's @name without the @, for the t.me link
    public string? BotUsername { get; set; }

    // How long each "any new message?" call waits on Telegram's side
    public int PollTimeoutSeconds { get; set; } = 25;

    // Minutes after the last change before the pinned summary is refreshed (several entries become one refresh)
    public int RefreshDelayMinutes { get; set; } = 5;

    // Minutes a link code works
    public int LinkCodeMinutes { get; set; } = 10;

    // Telegram's API; changed only to test against a fake server
    public string ApiBaseUrl { get; set; } = "https://api.telegram.org/";

    public bool Enabled => !string.IsNullOrWhiteSpace(BotToken);
}
