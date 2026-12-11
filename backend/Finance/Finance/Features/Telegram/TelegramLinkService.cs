using System.Security.Cryptography;
using Finance.Entities;
using Microsoft.Extensions.Options;

namespace Finance.Features.Telegram;

public class TelegramLinkService : ITelegramLinkService
{
    // Letters and digits that can't be mixed up, for codes typed by hand (/start <code>)
    private const string CodeChars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    private readonly ITelegramLinkRepository _repository;
    private readonly TelegramOptions _options;
    private readonly TimeProvider _timeProvider;

    public TelegramLinkService(ITelegramLinkRepository repository, IOptions<TelegramOptions> options, TimeProvider timeProvider)
    {
        _repository = repository;
        _options = options.Value;
        _timeProvider = timeProvider;
    }

    private DateTime Now => _timeProvider.GetUtcNow().UtcDateTime;

    public async Task<TelegramStatusResponse> GetStatusAsync(Guid userId)
    {
        var link = await _repository.GetByUserIdAsync(userId);
        return new TelegramStatusResponse(
            _options.Enabled, _options.BotUsername, link?.ChatId != null, link?.LinkedAt, link?.SummarySentAt);
    }

    // A new code replaces the previous one; the chat already linked stays until another code is used
    public async Task<TelegramLinkCodeResponse> CreateLinkCodeAsync(Guid userId)
    {
        var link = await _repository.GetByUserIdAsync(userId);
        if (link == null)
        {
            link = new TelegramLink { UserId = userId };
            _repository.Add(link);
        }

        link.LinkCode = RandomNumberGenerator.GetString(CodeChars, 10);
        link.LinkCodeExpiresAt = Now.AddMinutes(_options.LinkCodeMinutes);
        await _repository.SaveChangesAsync();

        var url = string.IsNullOrWhiteSpace(_options.BotUsername)
            ? null
            : $"https://t.me/{_options.BotUsername}?start={link.LinkCode}";
        return new TelegramLinkCodeResponse(link.LinkCode, url, link.LinkCodeExpiresAt.Value);
    }

    public async Task<bool> UnlinkAsync(Guid userId)
    {
        var link = await _repository.GetByUserIdAsync(userId);
        if (link?.ChatId == null)
        {
            return false;
        }

        ClearChat(link);
        await _repository.SaveChangesAsync();
        return true;
    }

    public async Task<bool> LinkChatAsync(string code, long chatId)
    {
        var link = await _repository.GetByCodeAsync(code.Trim().ToUpperInvariant());
        if (link == null || link.LinkCodeExpiresAt == null || link.LinkCodeExpiresAt < Now)
        {
            return false;
        }

        // A chat belongs to one user: linked to someone else before, it moves to this user
        var previous = await _repository.GetByChatIdAsync(chatId);
        if (previous != null && previous.UserId != link.UserId)
        {
            ClearChat(previous);
            await _repository.SaveChangesAsync();
        }

        if (link.ChatId != chatId)
        {
            link.PinnedMessageId = null; // other chat: the summary is sent again there
        }
        link.ChatId = chatId;
        link.LinkedAt = Now;
        link.LinkCode = null;
        link.LinkCodeExpiresAt = null;
        link.SummaryDirtyAt = DateTime.UnixEpoch; // send the summary right away
        link.SummarySentAt = null;
        await _repository.SaveChangesAsync();
        return true;
    }

    public async Task<bool> RequestRefreshAsync(Guid userId)
    {
        var link = await _repository.GetByUserIdAsync(userId);
        if (link?.ChatId == null)
        {
            return false;
        }

        link.SummaryDirtyAt = DateTime.UnixEpoch;
        await _repository.SaveChangesAsync();
        return true;
    }

    private static void ClearChat(TelegramLink link)
    {
        link.ChatId = null;
        link.LinkedAt = null;
        link.PinnedMessageId = null;
        link.SummaryDirtyAt = null;
        link.SummarySentAt = null;
    }
}
