using Finance.Enums;

namespace Finance.Features.Imports;

// An account or category written in a way the app doesn't know, once per name (case, accents and extra spaces don't
// matter). Type = the type of the rows, for categories. Suggestion = the closest account or category (by name or
// alias), to pick it for this import or, for a category, save the name as its alias
public record ImportUnknownNameResponse(
    string Name,
    CategoryType? Type,
    int Lines,
    Guid? SuggestionId,
    string? SuggestionName
);
