using Finance.Enums;

namespace Finance.DTOs.Category;

public record CategoryResponse(
    Guid Id,
    string Name,
    CategoryType Type,
    IReadOnlyList<string> Aliases, // lowercase, in alphabetical order
    DateTime CreatedAt
);
