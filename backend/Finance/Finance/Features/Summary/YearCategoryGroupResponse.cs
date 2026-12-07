namespace Finance.Features.Summary;

// One group in the year (a row of the "by category" table): its total and the 12 months, each the group's
// own expenses plus its subcategories', as in the monthly summary. Categories are its lines, the biggest first
public record YearCategoryGroupResponse(
    Guid? CategoryId,
    string? Name,
    string? Color,
    decimal Total,
    IReadOnlyList<decimal> Months,
    IReadOnlyList<YearCategoryResponse> Categories
);
