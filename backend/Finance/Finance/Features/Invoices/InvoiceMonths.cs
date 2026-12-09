using Finance.Features.CreditCards;

namespace Finance.Features.Invoices;

// The "month" of a card is the period of its invoice, not the calendar month: an invoice belongs to the month
// where most of its period falls (Picpay 26/11–28/12 and Nubank 05/12–04/01 are both December). The periods
// come from the invoices already created and, beyond them, from the card's estimate (InvoiceDates)
public static class InvoiceMonths
{
    // An invoice period: purchases from Start up to the day before Closing (the closing day is the next one's)
    public sealed record Period(DateOnly Start, DateOnly Closing, DateOnly Due)
    {
        public DateOnly End => Closing.AddDays(-1);
        public DateOnly Month => MonthOf(Start, Closing);
        public bool Contains(DateOnly date) => date >= Start && date < Closing;
    }

    // The first day of the month that holds most days of [start, closing); a tie goes to the later month
    public static DateOnly MonthOf(DateOnly start, DateOnly closing)
    {
        var best = new DateOnly(start.Year, start.Month, 1);
        var bestDays = -1;
        var cursor = start;
        while (cursor < closing)
        {
            var monthStart = new DateOnly(cursor.Year, cursor.Month, 1);
            var nextMonth = monthStart.AddMonths(1);
            var end = nextMonth < closing ? nextMonth : closing;
            var days = end.DayNumber - cursor.DayNumber;
            if (days >= bestDays)
            {
                best = monthStart;
                bestDays = days;
            }
            cursor = end;
        }
        return best;
    }

    // The card's invoice periods covering [from, to], one after the other with no gap: the stored invoices
    // (each starting on the previous one's closing, the first a month before its own closing, as on the
    // Invoices screen) and estimated ones before and after them
    public static IReadOnlyList<Period> Periods(
        IReadOnlyList<(DateOnly Closing, DateOnly Due)> stored,
        int dueDay,
        int closingDaysBeforeDue,
        DateOnly from,
        DateOnly to)
    {
        var periods = new List<Period>();
        if (stored.Count == 0)
        {
            var open = InvoiceDates.OpenInvoice(from, dueDay, closingDaysBeforeDue);
            var previous = InvoiceDates.PreviousBefore(open.Closing, open.Due, dueDay, closingDaysBeforeDue);
            periods.Add(new Period(previous.Closing, open.Closing, open.Due));
        }
        else
        {
            DateOnly? previousClosing = null;
            foreach (var (closing, due) in stored.OrderBy(i => i.Closing))
            {
                periods.Add(new Period(InvoiceSchedule.PeriodStart(previousClosing, closing), closing, due));
                previousClosing = closing;
            }
        }

        // Estimated invoices before: each one ends where the next one starts
        while (periods[0].Start > from)
        {
            var first = periods[0];
            var before = InvoiceDates.PreviousBefore(first.Closing, first.Due, dueDay, closingDaysBeforeDue);
            var beforeStart = InvoiceDates.PreviousBefore(first.Start, before.Due, dueDay, closingDaysBeforeDue).Closing;
            periods.Insert(0, new Period(beforeStart, first.Start, before.Due));
        }

        // And after
        while (periods[^1].Closing <= to)
        {
            var last = periods[^1];
            var next = InvoiceDates.NextAfter(last.Closing, last.Due, dueDay, closingDaysBeforeDue);
            periods.Add(new Period(last.Closing, next.Closing, next.Due));
        }

        return periods;
    }

    // Dates of the installments of a card purchase: the first on the purchase date and each of the others on the
    // first day of the following invoices (the closing day), one installment per invoice
    public static IReadOnlyList<DateOnly> InstallmentDates(
        IReadOnlyList<(DateOnly Closing, DateOnly Due)> stored,
        int dueDay,
        int closingDaysBeforeDue,
        DateOnly firstDate,
        int count)
    {
        var periods = Periods(stored, dueDay, closingDaysBeforeDue, firstDate, firstDate.AddMonths(count + 1));
        var index = periods.ToList().FindIndex(p => p.Contains(firstDate));
        return Enumerable.Range(0, count)
            .Select(i => i == 0 ? firstDate : periods[index + i].Start)
            .ToList();
    }
}
