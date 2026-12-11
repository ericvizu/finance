namespace Finance.Features.QuickEntry;

public interface IQuickEntryService
{
    // today: what "hoje" means in the text (and the date when none is written)
    Task<QuickEntryPreview> PreviewAsync(Guid userId, string text, DateOnly today);

    // A shortcut as a preview, on the given day; amount fills a shortcut without one (null = keep the shortcut's).
    // Null when the shortcut isn't the user's
    Task<QuickEntryPreview?> FromShortcutAsync(Guid userId, Guid shortcutId, DateOnly day, decimal? amount = null);

    // Saves a ready preview as an expense (with its items) or an income; the new entry's id
    Task<Guid> SaveAsync(Guid userId, QuickEntryPreview preview);
}
