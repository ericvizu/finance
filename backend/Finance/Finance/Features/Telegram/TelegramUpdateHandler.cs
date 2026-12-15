using Finance.Entities;
using Finance.Features.QuickEntry;
using Finance.Features.Shortcuts;
using Finance.Shared;

namespace Finance.Features.Telegram;

// What the bot does with each message it receives. Only linked chats get data; "/start <code>" links a chat.
// A text that isn't a command is a quick entry ("8,75 coca picpay"): the bot shows what it understood with
// Salvar/Cancelar, and saves only on the tap
public class TelegramUpdateHandler
{
    public const string NotLinkedText =
        "Este chat não está ligado a uma conta do Finance. No app, abra <b>Telegram</b>, toque em " +
        "<b>Gerar link</b> e abra o link aqui no celular.";

    private readonly ITelegramBotClient _bot;
    private readonly ITelegramLinkService _linkService;
    private readonly ITelegramLinkRepository _linkRepository;
    private readonly TelegramSummaryBuilder _builder;
    private readonly TelegramSummaryRefresher _refresher;
    private readonly IQuickEntryService _quickEntry;
    private readonly TelegramPendingEntries _pending;
    private readonly IShortcutService _shortcuts;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<TelegramUpdateHandler> _logger;

    public TelegramUpdateHandler(
        ITelegramBotClient bot,
        ITelegramLinkService linkService,
        ITelegramLinkRepository linkRepository,
        TelegramSummaryBuilder builder,
        TelegramSummaryRefresher refresher,
        IQuickEntryService quickEntry,
        TelegramPendingEntries pending,
        IShortcutService shortcuts,
        TimeProvider timeProvider,
        ILogger<TelegramUpdateHandler> logger)
    {
        _bot = bot;
        _linkService = linkService;
        _linkRepository = linkRepository;
        _builder = builder;
        _refresher = refresher;
        _quickEntry = quickEntry;
        _pending = pending;
        _shortcuts = shortcuts;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    // Shown in Telegram's menu when the user types "/"
    public static readonly IReadOnlyList<(string Command, string Description)> Commands =
    [
        ("resumo", "Resumo do mês agora (e atualiza o fixado)"),
        ("mes", "Despesas do mês por categoria"),
        ("marcadores", "Gasto do mês por marcador"),
        ("atalhos", "Seus atalhos como botões"),
        ("ajuda", "O que o bot faz")
    ];

    public async Task HandleAsync(TelegramUpdate update, CancellationToken ct = default)
    {
        if (update.CallbackQuery is { } callback)
        {
            await HandleCallbackAsync(callback, ct);
            return;
        }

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

    private async Task HandleLinkedAsync(
        TelegramLink link, string command, string argument, TelegramMessage message, CancellationToken ct)
    {
        var chatId = message.Chat.Id;
        switch (command)
        {
            case "/resumo":
                await _bot.SendMessageAsync(chatId, await _refresher.RefreshAsync(link, ct), ct: ct);
                break;
            case "/mes":
                var categories = await _builder.BuildMonthCategoriesAsync(link.UserId);
                await _bot.SendMessageAsync(chatId, TelegramSummaryFormatter.MonthCategories(categories), ct: ct);
                break;
            case "/marcadores":
                var tags = await _builder.BuildMonthTagsAsync(link.UserId);
                await _bot.SendMessageAsync(chatId, TelegramSummaryFormatter.MonthTags(tags), ct: ct);
                break;
            case "/atalhos":
                _pending.TakeAwaiting(chatId);
                var shortcuts = await _shortcuts.GetAllByUserIdAsync(link.UserId);
                if (shortcuts.Count == 0)
                {
                    await _bot.SendMessageAsync(chatId, TelegramEntryFormatter.NoShortcuts, ct: ct);
                    break;
                }
                await _bot.SendMessageAsync(
                    chatId,
                    TelegramEntryFormatter.ShortcutsTitle,
                    TelegramEntryFormatter.ShortcutButtons(shortcuts.Select(s => (s.Id, s.Name, s.Amount))),
                    ct);
                break;
            case "" when argument.Length > 0:
                // The amount of a shortcut tapped just before; anything else is a normal quick entry
                if (_pending.TakeAwaiting(chatId) is { } awaiting && awaiting.UserId == link.UserId
                    && QuickEntryParser.ParseAmount(argument.Replace(" ", "")) is { } amount and > 0)
                {
                    var fromShortcut = await _quickEntry.FromShortcutAsync(
                        link.UserId, awaiting.ShortcutId, MessageDay(message), amount);
                    if (fromShortcut != null)
                    {
                        await SendPreviewAsync(link, fromShortcut, chatId, ct);
                        break;
                    }
                }
                await PreviewEntryAsync(link, argument, MessageDay(message), chatId, ct);
                break;
            default:
                await _bot.SendMessageAsync(chatId, HelpText, ct: ct);
                break;
        }
    }

    // The day the message was sent, in Brasília: with the PC off it may be read hours later, and "hoje" (or no date)
    // is still the day it was written
    private DateOnly MessageDay(TelegramMessage message) =>
        BrasiliaClock.Today(new FixedClock(DateTimeOffset.FromUnixTimeSeconds(message.Date)));

    private async Task PreviewEntryAsync(TelegramLink link, string text, DateOnly day, long chatId, CancellationToken ct)
    {
        await SendPreviewAsync(link, await _quickEntry.PreviewAsync(link.UserId, text, day), chatId, ct);
    }

    private async Task SendPreviewAsync(TelegramLink link, QuickEntryPreview preview, long chatId, CancellationToken ct)
    {
        if (!preview.Ready)
        {
            await _bot.SendMessageAsync(chatId, TelegramEntryFormatter.Missing(preview), ct: ct);
            return;
        }

        var id = _pending.Add(link.UserId, chatId, preview);
        await _bot.SendMessageAsync(chatId, TelegramEntryFormatter.Preview(preview), TelegramEntryFormatter.Buttons(id), ct);
    }

    // Salvar / Cancelar under a preview ("qe:save:<id>", "qe:cancel:<id>")
    private async Task HandleCallbackAsync(TelegramCallbackQuery callback, CancellationToken ct)
    {
        if (callback.Message is not { } message || callback.Data is not { } data)
        {
            await _bot.AnswerCallbackAsync(callback.Id, ct: ct);
            return;
        }

        var chatId = message.Chat.Id;
        var link = await _linkRepository.GetByChatIdAsync(chatId);
        if (link == null)
        {
            await _bot.AnswerCallbackAsync(callback.Id, "Este chat não está ligado.", ct);
            return;
        }

        var parts = data.Split(':');
        if (parts is ["sc", var shortcutText] && Guid.TryParse(shortcutText, out var shortcutId))
        {
            await _bot.AnswerCallbackAsync(callback.Id, ct: ct);
            // Tapped now: the entry is for today (in Brasília)
            var fromShortcut = await _quickEntry.FromShortcutAsync(link.UserId, shortcutId, BrasiliaClock.Today(_timeProvider));
            if (fromShortcut == null)
            {
                await _bot.SendMessageAsync(chatId, "Esse atalho não existe mais. Mande /atalhos de novo.", ct: ct);
            }
            else if (fromShortcut.Amount == null)
            {
                _pending.AwaitAmount(chatId, link.UserId, shortcutId);
                var name = (await _shortcuts.GetByIdAsync(shortcutId, link.UserId))?.Name ?? fromShortcut.Description;
                await _bot.SendMessageAsync(chatId, TelegramEntryFormatter.AskAmount(name), ct: ct);
            }
            else
            {
                await SendPreviewAsync(link, fromShortcut, chatId, ct);
            }
            return;
        }

        if (parts is ["qe", var action and ("save" or "cancel"), var id])
        {
            var pending = _pending.Take(id, chatId);
            if (pending == null || pending.UserId != link.UserId)
            {
                await _bot.AnswerCallbackAsync(callback.Id, ct: ct);
                await _bot.EditMessageAsync(chatId, message.MessageId, TelegramEntryFormatter.Expired, ct: ct);
                return;
            }

            if (action == "cancel")
            {
                await _bot.AnswerCallbackAsync(callback.Id, "Cancelado", ct);
                await _bot.EditMessageAsync(chatId, message.MessageId, TelegramEntryFormatter.Canceled(pending.Preview), ct: ct);
                return;
            }

            try
            {
                await _quickEntry.SaveAsync(link.UserId, pending.Preview);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                _logger.LogWarning("Telegram: quick entry not saved ({Error})", e.Message);
                await _bot.AnswerCallbackAsync(callback.Id, "Não salvou", ct);
                await _bot.EditMessageAsync(
                    chatId, message.MessageId, TelegramEntryFormatter.Failed(pending.Preview, e.Message), ct: ct);
                return;
            }

            await _bot.AnswerCallbackAsync(callback.Id, "Lançado", ct);
            await _bot.EditMessageAsync(chatId, message.MessageId, TelegramEntryFormatter.Saved(pending.Preview), ct: ct);
            await RefreshPinnedAsync(link, ct);
            return;
        }

        await _bot.AnswerCallbackAsync(callback.Id, ct: ct);
    }

    // Right after an entry saved here, the pinned summary is edited (no new message in the chat) instead of waiting
    // the refresh delay. If it fails, the change mark stays and the refresh loop tries again later
    private async Task RefreshPinnedAsync(TelegramLink link, CancellationToken ct)
    {
        try
        {
            await _linkRepository.ReloadAsync(link); // the save just marked the summary as changed
            await _refresher.RefreshAsync(link, ct);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            _logger.LogWarning("Telegram: could not refresh the summary after an entry ({Error})", e.Message);
        }
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    public const string HelpText =
        "O resumo do mês fica fixado no topo deste chat. Um lançamento feito aqui atualiza o fixado na hora; " +
        "um feito no app, uns minutos depois (com o PC ligado).\n\n" +
        "Para lançar, escreva como no lançamento rápido do app, por exemplo <code>8,75 coca picpay</code>, " +
        "<code>uber 22,10 nubank ontem</code> ou <code>15 comida picpay = 10 monster + 5 pdq</code>. " +
        "O bot mostra o que entendeu e só salva quando você toca em Salvar.\n\n" +
        "/atalhos seus atalhos como botões\n" +
        "/resumo resumo do mês agora\n" +
        "/mes despesas do mês por categoria\n" +
        "/marcadores gasto do mês por marcador";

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
