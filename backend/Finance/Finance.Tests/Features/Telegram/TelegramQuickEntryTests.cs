using Finance.Entities;
using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Features.Invoices;
using Finance.Features.QuickEntry;
using Finance.Features.RecurringExpenses;
using Finance.Features.Shortcuts;
using Finance.Features.RecurringTransfers;
using Finance.Features.Summary;
using Finance.Features.Tags;
using Finance.Features.Telegram;
using Finance.Tests.Features.RecurringIncomes;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Finance.Tests.Features.Telegram;

public class TelegramQuickEntryTests
{
    private const long ChatId = 777;
    private static readonly DateTime Now = new(2026, 12, 11, 15, 0, 0, DateTimeKind.Utc);
    private readonly Guid _userId = Guid.NewGuid();
    private readonly ITelegramBotClient _bot = Substitute.For<ITelegramBotClient>();
    private readonly ITelegramLinkRepository _links = Substitute.For<ITelegramLinkRepository>();
    private readonly IQuickEntryService _quickEntry = Substitute.For<IQuickEntryService>();
    private readonly TelegramPendingEntries _pending = new(new FixedTimeProvider(Now));
    private readonly IShortcutService _shortcuts = Substitute.For<IShortcutService>();
    private readonly ISummaryService _summary = Substitute.For<ISummaryService>();
    private readonly TelegramLink _link;
    private readonly TelegramUpdateHandler _handler;

    private static QuickEntryPreview Ready(DateOnly date) => new(
        CategoryType.Expense, 8.75m, Guid.NewGuid(), "Picpay", Guid.NewGuid(), "Comida › Bebidas", Guid.NewGuid(), "Coca",
        date, "Coca", null, []);

    public TelegramQuickEntryTests()
    {
        _link = new TelegramLink { Id = Guid.NewGuid(), UserId = _userId, ChatId = ChatId, PinnedMessageId = 50 };
        _links.GetByChatIdAsync(ChatId).Returns(_link);
        _bot.SendMessageAsync(default, default!, default, default).ReturnsForAnyArgs(900);
        _bot.EditMessageAsync(default, default, default!, default, default).ReturnsForAnyArgs(true);

        // An empty month, enough for the pinned summary to be built
        _summary.GetMonthlyAsync(_userId, Arg.Any<int>(), Arg.Any<int>()).Returns(
            new MonthlySummaryResponse(2026, 12, 0, 0, 0, 0, [], [], [], [], []));
        var accounts = Substitute.For<IAccountService>();
        accounts.GetAllByUserIdAsync(_userId).Returns([]);
        var invoices = Substitute.For<IInvoiceService>();
        invoices.GetAllAsync(_userId, null).Returns([]);
        var recurringExpenses = Substitute.For<IRecurringExpenseService>();
        recurringExpenses.GetAllAsync(_userId).Returns([]);

        var clock = new FixedTimeProvider(Now);
        var builder = new TelegramSummaryBuilder(
            _summary, invoices, accounts, recurringExpenses, Substitute.For<IRecurringTransferService>(),
            Substitute.For<ITagService>(), clock);
        var refresher = new TelegramSummaryRefresher(
            _bot, builder, _links, clock, NullLogger<TelegramSummaryRefresher>.Instance);
        _handler = new TelegramUpdateHandler(
            _bot, Substitute.For<ITelegramLinkService>(), _links, builder, refresher, _quickEntry, _pending, _shortcuts,
            clock, NullLogger<TelegramUpdateHandler>.Instance);
    }

    private static TelegramUpdate Text(string text, DateTime sentUtc) => new(1, new TelegramMessage(
        10, new TelegramChat(ChatId), new DateTimeOffset(sentUtc).ToUnixTimeSeconds(), text));

    private static TelegramUpdate Tap(string data) => new(2, CallbackQuery: new TelegramCallbackQuery(
        "cb1", new TelegramMessage(900, new TelegramChat(ChatId), 0, "preview"), data));

    private string SentButtonData(int button)
    {
        var call = _bot.ReceivedCalls().First(c => c.GetMethodInfo().Name == nameof(ITelegramBotClient.SendMessageAsync));
        var buttons = (InlineKeyboardMarkup)call.GetArguments()[2]!;
        return buttons.InlineKeyboard[0][button].CallbackData;
    }

    [Fact]
    public async Task Text_UsesTheDayItWasSentInBrasilia()
    {
        // 02:00 UTC on the 11th is still the 10th, 23:00, in Brasília
        _quickEntry.PreviewAsync(_userId, "8,75 coca picpay", new DateOnly(2026, 12, 10)).Returns(Ready(new DateOnly(2026, 12, 10)));

        await _handler.HandleAsync(Text("8,75 coca picpay", new DateTime(2026, 12, 11, 2, 0, 0, DateTimeKind.Utc)));

        await _quickEntry.Received(1).PreviewAsync(_userId, "8,75 coca picpay", new DateOnly(2026, 12, 10));
        await _bot.Received(1).SendMessageAsync(
            ChatId, Arg.Is<string>(t => t.Contains("R$ 8,75") && t.Contains("10/12/2026")),
            Arg.Is<InlineKeyboardMarkup>(b => b.InlineKeyboard[0][0].Text == "Salvar" && b.InlineKeyboard[0][1].Text == "Cancelar"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Text_NotReady_SaysWhatIsMissingWithoutButtons()
    {
        var preview = Ready(new DateOnly(2026, 12, 11)) with { AccountId = null, AccountName = null, Missing = ["a conta"] };
        _quickEntry.PreviewAsync(_userId, "8,75 coca", Arg.Any<DateOnly>()).Returns(preview);

        await _handler.HandleAsync(Text("8,75 coca", Now));

        await _bot.Received(1).SendMessageAsync(
            ChatId, Arg.Is<string>(t => t.Contains("Faltou a conta")), null, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Save_SavesOnceAndEditsThePreview()
    {
        var preview = Ready(new DateOnly(2026, 12, 11));
        _quickEntry.PreviewAsync(_userId, "8,75 coca picpay", Arg.Any<DateOnly>()).Returns(preview);
        await _handler.HandleAsync(Text("8,75 coca picpay", Now));
        var save = SentButtonData(0);

        await _handler.HandleAsync(Tap(save));
        await _handler.HandleAsync(Tap(save)); // a second tap finds nothing

        await _quickEntry.Received(1).SaveAsync(_userId, preview);
        await _bot.Received(1).EditMessageAsync(
            ChatId, 900, Arg.Is<string>(t => t.StartsWith("✅ Lançado")), null, Arg.Any<CancellationToken>());
        await _bot.Received(1).EditMessageAsync(
            ChatId, 900, TelegramEntryFormatter.Expired, null, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Save_RefreshesThePinnedSummaryRightAway()
    {
        _quickEntry.PreviewAsync(_userId, "8,75 coca picpay", Arg.Any<DateOnly>()).Returns(Ready(new DateOnly(2026, 12, 11)));
        await _handler.HandleAsync(Text("8,75 coca picpay", Now));
        var save = SentButtonData(0);
        _bot.ClearReceivedCalls();

        await _handler.HandleAsync(Tap(save));

        Received.InOrder(() =>
        {
            _quickEntry.SaveAsync(_userId, Arg.Any<QuickEntryPreview>());
            _links.ReloadAsync(_link); // reads the change mark the save just set
            _bot.EditMessageAsync(ChatId, 50, Arg.Is<string>(t => t.Contains("Restante")), null, Arg.Any<CancellationToken>());
            _links.MarkSentAsync(_link.Id, 50, Now, Arg.Any<DateTime?>());
        });
        // Edits the pinned message only: nothing new in the chat
        await _bot.DidNotReceiveWithAnyArgs().SendMessageAsync(default, default!, default, default);
        await _bot.DidNotReceiveWithAnyArgs().PinMessageAsync(default, default, default);
    }

    [Fact]
    public async Task Save_RefreshFailing_StillSaysItWasSaved()
    {
        _quickEntry.PreviewAsync(_userId, "8,75 coca picpay", Arg.Any<DateOnly>()).Returns(Ready(new DateOnly(2026, 12, 11)));
        _summary.GetMonthlyAsync(_userId, Arg.Any<int>(), Arg.Any<int>())
            .Returns<MonthlySummaryResponse>(_ => throw new InvalidOperationException("db down"));
        await _handler.HandleAsync(Text("8,75 coca picpay", Now));

        await _handler.HandleAsync(Tap(SentButtonData(0)));

        await _quickEntry.Received(1).SaveAsync(_userId, Arg.Any<QuickEntryPreview>());
        await _bot.Received(1).EditMessageAsync(
            ChatId, 900, Arg.Is<string>(t => t.StartsWith("✅ Lançado")), null, Arg.Any<CancellationToken>());
        // Not marked as sent: the refresh loop tries again later
        await _links.DidNotReceiveWithAnyArgs().MarkSentAsync(default, default, default, default);
    }

    [Fact]
    public async Task Cancel_DoesNotSave()
    {
        _quickEntry.PreviewAsync(_userId, "8,75 coca picpay", Arg.Any<DateOnly>()).Returns(Ready(new DateOnly(2026, 12, 11)));
        await _handler.HandleAsync(Text("8,75 coca picpay", Now));

        await _handler.HandleAsync(Tap(SentButtonData(1)));

        await _quickEntry.DidNotReceiveWithAnyArgs().SaveAsync(default, default!);
        await _bot.Received(1).EditMessageAsync(
            ChatId, 900, Arg.Is<string>(t => t.StartsWith("❌ Cancelado")), null, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Save_Failing_ShowsTheReason()
    {
        _quickEntry.PreviewAsync(_userId, "8,75 coca picpay", Arg.Any<DateOnly>()).Returns(Ready(new DateOnly(2026, 12, 11)));
        _quickEntry.SaveAsync(_userId, Arg.Any<QuickEntryPreview>()).Returns<Guid>(_ => throw new ArgumentException("Account not found."));
        await _handler.HandleAsync(Text("8,75 coca picpay", Now));

        await _handler.HandleAsync(Tap(SentButtonData(0)));

        await _bot.Received(1).EditMessageAsync(
            ChatId, 900, Arg.Is<string>(t => t.Contains("Não deu para salvar: Account not found.")), null, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Tap_AfterRestart_SaysItExpired()
    {
        await _handler.HandleAsync(Tap("qe:save:unknownid"));

        await _bot.Received(1).EditMessageAsync(ChatId, 900, TelegramEntryFormatter.Expired, null, Arg.Any<CancellationToken>());
    }

    private static ShortcutResponse ShortcutOf(decimal? amount) =>
        new(Guid.NewGuid(), amount == null ? "Uber Picpay" : "Coca Picpay", CategoryType.Expense, Guid.NewGuid(), null, null,
            amount, "", 0);

    [Fact]
    public async Task Atalhos_ListsTheShortcutsAsButtons()
    {
        var coca = ShortcutOf(8.75m);
        var uber = ShortcutOf(null);
        _shortcuts.GetAllByUserIdAsync(_userId).Returns([coca, uber]);

        await _handler.HandleAsync(Text("/atalhos", Now));

        await _bot.Received(1).SendMessageAsync(
            ChatId, TelegramEntryFormatter.ShortcutsTitle,
            Arg.Is<InlineKeyboardMarkup>(b =>
                b.InlineKeyboard.Count == 1 && b.InlineKeyboard[0].Count == 2
                && b.InlineKeyboard[0][0].Text == "Coca Picpay · R$ 8,75" && b.InlineKeyboard[0][0].CallbackData == $"sc:{coca.Id:N}"
                && b.InlineKeyboard[0][1].Text == "Uber Picpay · R$ ?"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Atalhos_None_PointsToTheApp()
    {
        _shortcuts.GetAllByUserIdAsync(_userId).Returns([]);

        await _handler.HandleAsync(Text("/atalhos", Now));

        await _bot.Received(1).SendMessageAsync(ChatId, TelegramEntryFormatter.NoShortcuts, null, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ShortcutTap_WithAmount_ShowsThePreviewForToday()
    {
        var coca = ShortcutOf(8.75m);
        _quickEntry.FromShortcutAsync(_userId, coca.Id, new DateOnly(2026, 12, 11), null).Returns(Ready(new DateOnly(2026, 12, 11)));

        await _handler.HandleAsync(Tap($"sc:{coca.Id:N}"));

        await _bot.Received(1).SendMessageAsync(
            ChatId, Arg.Is<string>(t => t.Contains("R$ 8,75")), Arg.Is<InlineKeyboardMarkup>(b => b.InlineKeyboard[0][0].Text == "Salvar"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ShortcutTap_WithoutAmount_AsksAndTheNextMessageCompletesIt()
    {
        var uber = ShortcutOf(null);
        var day = new DateOnly(2026, 12, 11);
        _quickEntry.FromShortcutAsync(_userId, uber.Id, day, null)
            .Returns(Ready(day) with { Amount = null, Missing = ["o valor"] });
        _quickEntry.FromShortcutAsync(_userId, uber.Id, day, 23.5m).Returns(Ready(day) with { Amount = 23.5m });
        _shortcuts.GetByIdAsync(uber.Id, _userId).Returns(uber);

        await _handler.HandleAsync(Tap($"sc:{uber.Id:N}"));
        await _handler.HandleAsync(Text("23,50", Now));

        await _bot.Received(1).SendMessageAsync(
            ChatId, TelegramEntryFormatter.AskAmount("Uber Picpay"), null, Arg.Any<CancellationToken>());
        await _bot.Received(1).SendMessageAsync(
            ChatId, Arg.Is<string>(t => t.Contains("R$ 23,50")), Arg.Any<InlineKeyboardMarkup>(), Arg.Any<CancellationToken>());
        await _quickEntry.DidNotReceiveWithAnyArgs().PreviewAsync(default, default!, default);
    }

    [Fact]
    public async Task ShortcutTap_WithoutAmount_OtherTextIsANormalEntry()
    {
        var uber = ShortcutOf(null);
        var day = new DateOnly(2026, 12, 11);
        _quickEntry.FromShortcutAsync(_userId, uber.Id, day, null)
            .Returns(Ready(day) with { Amount = null, Missing = ["o valor"] });
        _quickEntry.PreviewAsync(_userId, "8,75 coca picpay", day).Returns(Ready(day));

        await _handler.HandleAsync(Tap($"sc:{uber.Id:N}"));
        await _handler.HandleAsync(Text("8,75 coca picpay", Now));

        await _quickEntry.Received(1).PreviewAsync(_userId, "8,75 coca picpay", day);
        await _quickEntry.DidNotReceive().FromShortcutAsync(_userId, uber.Id, day, Arg.Is<decimal?>(a => a != null));
    }

    [Fact]
    public void Preview_Mixed_ListsTheItems()
    {
        var preview = new QuickEntryPreview(
            CategoryType.Expense, 15m, Guid.NewGuid(), "Picpay", null, null, null, null, new DateOnly(2026, 12, 11), "Comida",
            [
                new QuickEntryItemPreview(Guid.NewGuid(), "Comida › Bebidas", Guid.NewGuid(), "Monster", 10m, "", 2),
                new QuickEntryItemPreview(Guid.NewGuid(), "Comida › Lanches", null, null, 5m, "pão <de> queijo")
            ], []);

        Assert.Equal(
            "<b>Despesa</b> R$ 15,00 · Picpay\n" +
            "11/12/2026 · Comida\n" +
            "• R$ 10,00 Comida › Bebidas 2× #Monster\n" +
            "• R$ 5,00 Comida › Lanches (pão &lt;de&gt; queijo)",
            TelegramEntryFormatter.Preview(preview));
    }

    [Fact]
    public void Preview_Plain()
    {
        Assert.Equal(
            "<b>Despesa</b> R$ 8,75 · Picpay\nComida › Bebidas · #Coca\n11/12/2026 · Coca",
            TelegramEntryFormatter.Preview(Ready(new DateOnly(2026, 12, 11))));
    }

    [Fact]
    public void Preview_ShowsTheQuantity()
    {
        var withTag = Ready(new DateOnly(2026, 12, 11)) with { Quantity = 3 };
        var withoutTag = withTag with { TagId = null, TagName = null };

        Assert.Equal(
            "<b>Despesa</b> R$ 8,75 · Picpay\nComida › Bebidas · 3× #Coca\n11/12/2026 · Coca",
            TelegramEntryFormatter.Preview(withTag));
        Assert.Equal(
            "<b>Despesa</b> R$ 8,75 · Picpay\nComida › Bebidas · 3 un.\n11/12/2026 · Coca",
            TelegramEntryFormatter.Preview(withoutTag));
    }
}
