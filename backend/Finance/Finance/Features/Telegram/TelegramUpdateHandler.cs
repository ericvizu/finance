using Finance.Entities;

namespace Finance.Features.Telegram;

// What the bot does with each message it receives. Only linked chats get data; "/start <code>" links a chat
public class TelegramUpdateHandler
{
    public const string NotLinkedText =
        "Este chat não está ligado a uma conta do Finance. No app, abra <b>Telegram</b>, toque em " +
        "<b>Gerar link</b> e abra o link aqui no celular.";

    private readonly ITelegramBotClient _bot;
    private readonly ITelegramLinkService _linkService;
    private readonly ITelegramLinkRepository _linkRepository;

    public TelegramUpdateHandler(
        ITelegramBotClient bot, ITelegramLinkService linkService, ITelegramLinkRepository linkRepository)
    {
        _bot = bot;
        _linkService = linkService;
        _linkRepository = linkRepository;
    }

    public async Task HandleAsync(TelegramUpdate update, CancellationToken ct = default)
    {
        if (update.Message is not { Text: { } text } message)
        {
            return;
        }

        var chatId = message.Chat.Id;
        var (command, argument) = ParseCommand(text);
        if (command == "/start" && argument.Length > 0)
        {
            var linked = await _linkService.LinkChatAsync(argument, chatId);
            await _bot.SendMessageAsync(chatId, linked
                ? "Pronto, este chat está ligado ao Finance. O resumo do mês fica fixado aqui e se atualiza sozinho " +
                  "depois de cada lançamento (com o PC ligado)."
                : "Esse código não vale mais. Gere outro no app, em <b>Telegram</b>.", ct: ct);
            return;
        }

        var link = await _linkRepository.GetByChatIdAsync(chatId);
        if (link == null)
        {
            await _bot.SendMessageAsync(chatId, NotLinkedText, ct: ct);
            return;
        }

        await HandleLinkedAsync(link, command, argument, message, ct);
    }

    protected virtual async Task HandleLinkedAsync(
        TelegramLink link, string command, string argument, TelegramMessage message, CancellationToken ct)
    {
        await _bot.SendMessageAsync(message.Chat.Id, HelpText, ct: ct);
    }

    public const string HelpText = "O resumo do mês fica fixado no topo deste chat.";

    // "/start@MeuBot ABC" -> ("/start", "ABC"); a text that is not a command -> ("", text)
    public static (string Command, string Argument) ParseCommand(string text)
    {
        var trimmed = text.Trim();
        if (!trimmed.StartsWith('/'))
        {
            return ("", trimmed);
        }

        var space = trimmed.IndexOf(' ');
        var command = space < 0 ? trimmed : trimmed[..space];
        var argument = space < 0 ? "" : trimmed[(space + 1)..].Trim();
        var at = command.IndexOf('@');
        return ((at < 0 ? command : command[..at]).ToLowerInvariant(), argument);
    }
}
