using Finance.Enums;

namespace Finance.Features.Categories;

public record CategoryResponse(
    Guid Id,
    string Name,
    CategoryType Type,
    Guid? ParentId, // group this category belongs to; null for groups and standalone categories
    string? Color,
    IReadOnlyList<string> Aliases, // lowercase, in alphabetical order
    DateTime CreatedAt
);
