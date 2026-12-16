using Finance.Enums;

namespace Finance.Features.QuickEntry;

// What a quick entry text would save, with the names to show. Missing lists, in Portuguese, what keeps it from being
// saved (empty = ready). Without a type in the text it's an expense; without a date, the reference day
public record QuickEntryPreview(
    CategoryType Type,
    decimal? Amount,
    Guid? AccountId,
    string? AccountName,
    Guid? CategoryId,
    string? CategoryName,
    Guid? TagId,
    string? TagName,
    DateOnly Date,
    string Description,
    IReadOnlyList<QuickEntryItemPreview>? Items,
    IReadOnlyList<string> Missing,
    int? Quantity = null // "3*pdq": units bought (expense without items); null = not written (1)
)
{
    public bool Ready => Missing.Count == 0;
}

public record QuickEntryItemPreview(
    Guid? CategoryId,
    string? CategoryName,
    Guid? TagId,
    string? TagName,
    decimal? Amount,
    string Description,
    int? Quantity = null // "2*coca": units of the item; null = not written (1)
);
