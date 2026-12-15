using Finance.Data;
using Finance.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Features.Telegram;

public class TelegramLinkRepository : ITelegramLinkRepository
{
    private readonly AppDbContext _context;

    public TelegramLinkRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<TelegramLink?> GetByUserIdAsync(Guid userId)
    {
        return await _context.TelegramLinks.FirstOrDefaultAsync(l => l.UserId == userId);
    }

    public async Task<TelegramLink?> GetByCodeAsync(string code)
    {
        return await _context.TelegramLinks.FirstOrDefaultAsync(l => l.LinkCode == code);
    }

    public async Task<TelegramLink?> GetByChatIdAsync(long chatId)
    {
        return await _context.TelegramLinks.FirstOrDefaultAsync(l => l.ChatId == chatId);
    }

    public async Task<IReadOnlyList<TelegramLink>> GetDueForRefreshAsync(DateTime changedBefore, DateTime sentBefore)
    {
        return await _context.TelegramLinks
            .Where(l => l.ChatId != null
                && ((l.SummaryDirtyAt != null && l.SummaryDirtyAt <= changedBefore)
                    || (l.SummarySentAt != null && l.SummarySentAt < sentBefore)))
            .ToListAsync();
    }

    public async Task MarkSentAsync(Guid linkId, int pinnedMessageId, DateTime sentAt, DateTime? seenDirtyAt)
    {
        await _context.TelegramLinks
            .Where(l => l.Id == linkId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(l => l.PinnedMessageId, pinnedMessageId)
                .SetProperty(l => l.SummarySentAt, sentAt)
                .SetProperty(l => l.SummaryDirtyAt, l => l.SummaryDirtyAt == seenDirtyAt ? null : l.SummaryDirtyAt));
    }

    public async Task ReloadAsync(TelegramLink link)
    {
        await _context.Entry(link).ReloadAsync();
    }

    public void Add(TelegramLink link) => _context.TelegramLinks.Add(link);

    public async Task<bool> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync() > 0;
    }
}
