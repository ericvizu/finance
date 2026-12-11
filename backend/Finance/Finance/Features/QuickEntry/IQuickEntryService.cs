namespace Finance.Features.QuickEntry;

public interface IQuickEntryService
{
    // today: what "hoje" means in the text (and the date when none is written)
    Task<QuickEntryPreview> PreviewAsync(Guid userId, string text, DateOnly today);

    // Saves a ready preview as an expense (with its items) or an income; the new entry's id
    Task<Guid> SaveAsync(Guid userId, QuickEntryPreview preview);
}
