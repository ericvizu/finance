using Finance.Enums;

namespace Finance.Features.Shortcuts;

public record ShortcutResponse(
    Guid Id,
    string Name,
    CategoryType Type,
    Guid AccountId,
    Guid? CategoryId,
    Guid? TagId,
    decimal? Amount, // null: typed each time
    string Description,
    int Position
);
