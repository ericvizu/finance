namespace Finance.Features.CreditCards;

// Estimated dates of a card's invoices from its due day and "closes N days before the due date"
public static class InvoiceDates
{
    // The day in that month, or its last day when the month is shorter (31 → 30 in April, 28/29 in February)
    public static DateOnly DayInMonth(int year, int month, int day)
    {
        return new DateOnly(year, month, Math.Min(day, DateTime.DaysInMonth(year, month)));
    }

    // The invoice open on `today` (the one a purchase made today goes to): the first whose closing comes after
    // today. The closing day itself already belongs to the next invoice, the "best day to buy" of the banks.
    // E.g. due on the 5th, closing 7 days before: on 07/12 it closes 29/12 and is due 05/01
    public static (DateOnly Closing, DateOnly Due) OpenInvoice(DateOnly today, int dueDay, int closingDaysBeforeDue)
    {
        var month = new DateOnly(today.Year, today.Month, 1);
        while (true)
        {
            var due = DayInMonth(month.Year, month.Month, dueDay);
            var closing = due.AddDays(-closingDaysBeforeDue);
            if (closing > today)
            {
                return (closing, due);
            }
            month = month.AddMonths(1);
        }
    }

    // The invoice right after one (due next month on the card's due day). Skips a month if the dates wouldn't
    // come after the given ones (e.g. right after the due day changed)
    public static (DateOnly Closing, DateOnly Due) NextAfter(
        DateOnly closing, DateOnly due, int dueDay, int closingDaysBeforeDue)
    {
        var month = new DateOnly(due.Year, due.Month, 1).AddMonths(1);
        while (true)
        {
            var nextDue = DayInMonth(month.Year, month.Month, dueDay);
            var nextClosing = nextDue.AddDays(-closingDaysBeforeDue);
            if (nextClosing > closing && nextDue > due)
            {
                return (nextClosing, nextDue);
            }
            month = month.AddMonths(1);
        }
    }

    // The invoice right before one (due the month before), the mirror of NextAfter
    public static (DateOnly Closing, DateOnly Due) PreviousBefore(
        DateOnly closing, DateOnly due, int dueDay, int closingDaysBeforeDue)
    {
        var month = new DateOnly(due.Year, due.Month, 1).AddMonths(-1);
        while (true)
        {
            var previousDue = DayInMonth(month.Year, month.Month, dueDay);
            var previousClosing = previousDue.AddDays(-closingDaysBeforeDue);
            if (previousClosing < closing && previousDue < due)
            {
                return (previousClosing, previousDue);
            }
            month = month.AddMonths(-1);
        }
    }
}
