namespace Finance.Features.Transfers;

// Optional query string filters of the transfer list, e.g.
// GET api/transfer?from=2026-01-01&to=2026-01-31&accountId=...
public class TransferFilter
{
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    // Transfers that left or arrived in this account
    public Guid? AccountId { get; set; }

    // "from" after "to" would always return nothing, so it's treated as a bad request
    public void Validate()
    {
        if (From.HasValue && To.HasValue && From.Value > To.Value)
        {
            throw new ArgumentException("'from' cannot be later than 'to'.");
        }
    }
}
