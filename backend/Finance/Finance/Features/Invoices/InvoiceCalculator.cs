using Finance.Entities;
using Finance.Enums;

namespace Finance.Features.Invoices;

// Turns invoices (with their card account) plus daily amounts and payments into the responses
public static class InvoiceCalculator
{
    public static IReadOnlyList<InvoiceResponse> Build(
        IReadOnlyList<Invoice> invoices,
        IReadOnlyList<DailyAmount> expenses,
        IReadOnlyList<DailyAmount> incomes,
        IReadOnlyDictionary<Guid, decimal> paid,
        DateOnly today)
    {
        var result = new List<InvoiceResponse>();
        foreach (var card in invoices.GroupBy(i => i.AccountId))
        {
            DateOnly? previousClosing = null;
            foreach (var invoice in card.OrderBy(i => i.ClosingDate))
            {
                var start = InvoiceSchedule.PeriodStart(previousClosing, invoice.ClosingDate);
                bool InPeriod(DailyAmount d) =>
                    d.AccountId == invoice.AccountId && d.Date >= start && d.Date < invoice.ClosingDate;

                var purchases = expenses.Where(InPeriod).ToList();
                var purchasesTotal = purchases.Sum(d => d.Amount);
                var refunds = incomes.Where(InPeriod).Sum(d => d.Amount);
                var total = purchasesTotal - refunds;
                var paidTotal = paid.GetValueOrDefault(invoice.Id);
                var remaining = total - paidTotal;

                result.Add(new InvoiceResponse(
                    invoice.Id,
                    invoice.AccountId,
                    invoice.Account.Name,
                    start,
                    invoice.ClosingDate,
                    invoice.DueDate,
                    Status(invoice, remaining, today),
                    purchasesTotal,
                    refunds,
                    total,
                    paidTotal,
                    remaining,
                    purchases.Sum(d => d.Count)));

                previousClosing = invoice.ClosingDate;
            }
        }
        return result;
    }

    // Open until the closing day; then Paid once nothing is left (an invoice with nothing to pay is Paid too)
    private static InvoiceStatus Status(Invoice invoice, decimal remaining, DateOnly today)
    {
        if (today < invoice.ClosingDate)
        {
            return InvoiceStatus.Open;
        }
        return remaining <= 0 ? InvoiceStatus.Paid : InvoiceStatus.Closed;
    }
}
