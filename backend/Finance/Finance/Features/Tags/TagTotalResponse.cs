namespace Finance.Features.Tags;

// How much went to a tag in a period: expenses with the tag plus items with it (only the item's amount)
// Units: the quantities added up (3 pães de queijo in one purchase count 3); equals Count when no quantity was written
public record TagTotalResponse(Guid TagId, decimal Amount, int Count, int Units = 0);
