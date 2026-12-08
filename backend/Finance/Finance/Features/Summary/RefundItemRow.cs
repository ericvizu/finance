namespace Finance.Features.Summary;

// One item of the mixed purchase a refund refers to (the refund deducts from each item in proportion)
public record RefundItemRow(Guid? CategoryId, decimal Amount);
