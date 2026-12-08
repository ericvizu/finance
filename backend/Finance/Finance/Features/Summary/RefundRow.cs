namespace Finance.Features.Summary;

// A refund in a period, as the income repository returns it for the summaries: where the money came back, how
// much, and what it refunds (the expense's amount and category, or the items of a mixed purchase)
public record RefundRow(
    Guid AccountId,
    decimal Amount,
    decimal ExpenseAmount,
    Guid? CategoryId,
    IReadOnlyList<RefundItemRow> Items
);
