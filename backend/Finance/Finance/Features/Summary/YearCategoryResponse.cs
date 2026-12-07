namespace Finance.Features.Summary;

// One category line of a group in the year: the total and the 12 months (zeros when nothing went into it).
// CategoryId null = without category
public record YearCategoryResponse(
    Guid? CategoryId,
    string? Name,
    decimal Total,
    IReadOnlyList<decimal> Months
);
