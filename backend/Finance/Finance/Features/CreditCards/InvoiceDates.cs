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
}
