namespace Finance.Features.Tags;

// How much went to a tag in a period: expenses with the tag plus items with it (only the item's amount)
public record TagTotalResponse(Guid TagId, decimal Amount, int Count);
