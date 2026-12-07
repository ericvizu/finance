namespace Finance.Features.Summary;

// Total of one group in the month: the group's own expenses plus its subcategories' (Saúde = Remédio + Unimed +
// Psicóloga). A category without subcategories is a group of itself; CategoryId null = without category.
// Categories are the lines that make the total (the group itself, when something went straight into it, and
// each subcategory), the biggest first. Color is the group's (the subcategories use it)
public record CategoryGroupResponse(
    Guid? CategoryId,
    string? Name,
    string? Color,
    decimal Total,
    int Count,
    IReadOnlyList<CategorySummaryResponse> Categories
);
