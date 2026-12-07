namespace Finance.Features.Summary;

// Total of one category in the month; CategoryId null = without category. ParentId is the group, so the
// screen can add the subcategories up under it. Count = expenses (or items of a mixed purchase) or incomes
public record CategorySummaryResponse(
    Guid? CategoryId,
    string? Name,
    Guid? ParentId,
    decimal Total,
    int Count
);
