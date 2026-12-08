namespace Finance.Features.Accounts;

// What is settled with one person: OwedBefore = what you owed her before the month (negative: she owed you), the
// opposite of her account balance on that day; Sent and Received = the pix of the month (transfers to and from her)
public record PersonLedgerRow(Guid AccountId, decimal OwedBefore, decimal Sent, decimal Received);
