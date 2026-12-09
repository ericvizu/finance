namespace Finance.Features.Tags;

public record TagResponse(
    Guid Id,
    string Name,
    Guid? DefaultCategoryId,
    IReadOnlyList<string> Aliases, // lowercase, in alphabetical order
    DateTime CreatedAt
);
