namespace Finance.Features.Summary;

// Total of one account and one category in a period, as the repositories return it for the summaries.
// For a mixed purchase each item is a row of its own (the category is in the item); Count is how many
// expenses, items or incomes went into the total
public record SummaryRow(Guid AccountId, Guid? CategoryId, decimal Total, int Count);
