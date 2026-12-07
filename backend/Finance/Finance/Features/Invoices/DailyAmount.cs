namespace Finance.Features.Invoices;

// What a card spent (or received back) on one day: the invoice totals add these up by period
public record DailyAmount(Guid AccountId, DateOnly Date, decimal Amount, int Count);
