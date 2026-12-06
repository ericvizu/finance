namespace Finance.DTOs.Common;

// Optional query string filters for expense and income lists, e.g.
// GET api/expense?from=2026-01-01&to=2026-01-31&accountId=...&categoryId=...
public class TransactionFilter
{
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public Guid? AccountId { get; set; }
    public Guid? CategoryId { get; set; }

    // "from" after "to" would always return nothing, so it's treated as a bad request
    public void Validate()
    {
        if (From.HasValue && To.HasValue && From.Value > To.Value)
        {
            throw new ArgumentException("'from' cannot be later than 'to'.");
        }
    }
}
