using Finance.Features.CreditCards;

namespace Finance.Features.Invoices;

// Which invoices a card still needs, and the period each one covers
public static class InvoiceSchedule
{
    // Dates of the missing invoices, so that today and every purchase of the card fall in one: forward until
    // an invoice closes after today and after the last movement (a future purchase), backward until the first
    // one covers the oldest movement. Without any invoice, it starts from the one open on the oldest movement
    // (or today). New invoices use the card's current due day and closing estimate; existing ones keep theirs
    public static IReadOnlyList<(DateOnly Closing, DateOnly Due)> Missing(
        IReadOnlyList<(DateOnly Closing, DateOnly Due)> existing,
        DateOnly today,
        DateOnly? firstMovement,
        DateOnly? lastMovement,
        int dueDay,
        int closingDaysBeforeDue)
    {
        var missing = new List<(DateOnly Closing, DateOnly Due)>();
        var ordered = existing.OrderBy(i => i.Closing).ToList();

        if (ordered.Count == 0)
        {
            var start = firstMovement is { } f && f < today ? f : today;
            var open = InvoiceDates.OpenInvoice(start, dueDay, closingDaysBeforeDue);
            missing.Add(open);
            ordered.Add(open);
        }

        var last = ordered[^1];
        var reference = lastMovement is { } l && l > today ? l : today;
        while (last.Closing <= reference)
        {
            last = InvoiceDates.NextAfter(last.Closing, last.Due, dueDay, closingDaysBeforeDue);
            missing.Add(last);
        }

        var first = ordered[0];
        while (firstMovement is { } oldest && oldest < PeriodStart(null, first.Closing))
        {
            first = InvoiceDates.PreviousBefore(first.Closing, first.Due, dueDay, closingDaysBeforeDue);
            missing.Add(first);
        }

        return missing;
    }

    // The period of an invoice starts on the previous invoice's closing; the first one starts a month before
    // its own closing
    public static DateOnly PeriodStart(DateOnly? previousClosing, DateOnly closing)
    {
        return previousClosing ?? closing.AddMonths(-1);
    }
}
