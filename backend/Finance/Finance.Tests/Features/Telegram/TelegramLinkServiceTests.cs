using Finance.Entities;
using Finance.Tests.Features.RecurringIncomes;
using Finance.Features.Telegram;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace Finance.Tests.Features.Telegram;

public class TelegramLinkServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 11, 15, 0, 0, DateTimeKind.Utc);
    private readonly ITelegramLinkRepository _repository = Substitute.For<ITelegramLinkRepository>();
    private readonly TelegramLinkService _service;
    private readonly Guid _userId = Guid.NewGuid();

    public TelegramLinkServiceTests()
    {
        var options = Options.Create(new TelegramOptions { BotToken = "x", BotUsername = "FinanceBot" });
        _service = new TelegramLinkService(_repository, options, new FixedTimeProvider(Now));
    }

    [Fact]
    public async Task CreateLinkCodeAsync_FirstTime_CreatesTheLinkWithACodeFor10Minutes()
    {
        TelegramLink? added = null;
        _repository.When(r => r.Add(Arg.Any<TelegramLink>())).Do(c => added = c.Arg<TelegramLink>());

        var result = await _service.CreateLinkCodeAsync(_userId);

        Assert.NotNull(added);
        Assert.Equal(_userId, added.UserId);
        Assert.Equal(10, result.Code.Length);
        Assert.Equal(added.LinkCode, result.Code);
        Assert.Equal(Now.AddMinutes(10), result.ExpiresAt);
        Assert.Equal($"https://t.me/FinanceBot?start={result.Code}", result.Url);
    }

    [Fact]
    public async Task CreateLinkCodeAsync_AgainKeepsTheLinkedChatAndReplacesTheCode()
    {
        var link = new TelegramLink { UserId = _userId, ChatId = 42, LinkCode = "OLDCODE123" };
        _repository.GetByUserIdAsync(_userId).Returns(link);

        var result = await _service.CreateLinkCodeAsync(_userId);

        _repository.DidNotReceive().Add(Arg.Any<TelegramLink>());
        Assert.NotEqual("OLDCODE123", result.Code);
        Assert.Equal(42, link.ChatId);
    }

    [Fact]
    public async Task LinkChatAsync_ValidCode_LinksTheChatUsesTheCodeAndAsksForTheSummary()
    {
        var link = new TelegramLink
        {
            UserId = _userId, LinkCode = "ABCDE23456", LinkCodeExpiresAt = Now.AddMinutes(3), SummarySentAt = Now.AddDays(-1)
        };
        _repository.GetByCodeAsync("ABCDE23456").Returns(link);

        var linked = await _service.LinkChatAsync(" abcde23456 ", 777);

        Assert.True(linked);
        Assert.Equal(777, link.ChatId);
        Assert.Equal(Now, link.LinkedAt);
        Assert.Null(link.LinkCode);
        Assert.Null(link.LinkCodeExpiresAt);
        Assert.NotNull(link.SummaryDirtyAt);
        Assert.Null(link.SummarySentAt); // the old chat's time isn't shown as this one's
    }

    [Fact]
    public async Task LinkChatAsync_ExpiredCode_DoesNotLink()
    {
        var link = new TelegramLink { UserId = _userId, LinkCode = "ABCDE23456", LinkCodeExpiresAt = Now.AddSeconds(-1) };
        _repository.GetByCodeAsync("ABCDE23456").Returns(link);

        Assert.False(await _service.LinkChatAsync("ABCDE23456", 777));
        Assert.Null(link.ChatId);
    }

    [Fact]
    public async Task LinkChatAsync_UnknownCode_DoesNotLink()
    {
        Assert.False(await _service.LinkChatAsync("NOPE", 777));
        await _repository.DidNotReceive().SaveChangesAsync();
    }

    [Fact]
    public async Task LinkChatAsync_ChatOfAnotherUser_MovesToThisUser()
    {
        var other = new TelegramLink { UserId = Guid.NewGuid(), ChatId = 777, PinnedMessageId = 5, SummaryDirtyAt = Now };
        var link = new TelegramLink { UserId = _userId, LinkCode = "ABCDE23456", LinkCodeExpiresAt = Now.AddMinutes(3) };
        _repository.GetByCodeAsync("ABCDE23456").Returns(link);
        _repository.GetByChatIdAsync(777).Returns(other);

        Assert.True(await _service.LinkChatAsync("ABCDE23456", 777));

        Assert.Null(other.ChatId);
        Assert.Null(other.PinnedMessageId);
        Assert.Null(other.SummaryDirtyAt);
        Assert.Equal(777, link.ChatId);
    }

    [Fact]
    public async Task LinkChatAsync_OtherChat_ForgetsThePinnedMessage()
    {
        var link = new TelegramLink
        {
            UserId = _userId, ChatId = 1, PinnedMessageId = 9, LinkCode = "ABCDE23456", LinkCodeExpiresAt = Now.AddMinutes(3)
        };
        _repository.GetByCodeAsync("ABCDE23456").Returns(link);

        await _service.LinkChatAsync("ABCDE23456", 2);

        Assert.Null(link.PinnedMessageId);
    }

    [Fact]
    public async Task UnlinkAsync_ClearsTheChat()
    {
        var link = new TelegramLink { UserId = _userId, ChatId = 777, LinkedAt = Now, PinnedMessageId = 3 };
        _repository.GetByUserIdAsync(_userId).Returns(link);

        Assert.True(await _service.UnlinkAsync(_userId));
        Assert.Null(link.ChatId);
        Assert.Null(link.PinnedMessageId);
    }

    [Fact]
    public async Task UnlinkAsync_NothingLinked_ReturnsFalse()
    {
        _repository.GetByUserIdAsync(_userId).Returns(new TelegramLink { UserId = _userId });

        Assert.False(await _service.UnlinkAsync(_userId));
    }

    [Fact]
    public async Task GetStatusAsync_WithoutToken_IsDisabled()
    {
        var service = new TelegramLinkService(_repository, Options.Create(new TelegramOptions()), new FixedTimeProvider(Now));

        var status = await service.GetStatusAsync(_userId);

        Assert.False(status.Enabled);
        Assert.False(status.Linked);
    }

    [Theory]
    [InlineData("/start ABC", "/start", "ABC")]
    [InlineData("/start@FinanceBot  ABC ", "/start", "ABC")]
    [InlineData("/RESUMO", "/resumo", "")]
    [InlineData("  8,75 coca picpay ", "", "8,75 coca picpay")]
    public void ParseCommand_SplitsCommandAndArgument(string text, string command, string argument)
    {
        Assert.Equal((command, argument), TelegramUpdateHandler.ParseCommand(text));
    }
}
