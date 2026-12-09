namespace Finance.Features.Installments;

// How a purchase splits into installments: equal values, the cents that don't split evenly in the first one.
// The dates are given for a card (one installment per invoice, see InvoiceCalendar.InstallmentDates); for any
// other account, one per month from the purchase date (day 31 falls on the last day of shorter months)
public static class InstallmentPlan
{
    public static IReadOnlyList<(int Number, DateOnly Date, decimal Amount)> Build(
        decimal total, int count, DateOnly firstDate, IReadOnlyList<DateOnly>? dates = null)
    {
        var cents = (long)Math.Round(total * 100, MidpointRounding.AwayFromZero);
        if (cents < count)
        {
            throw new ArgumentException("Total amount must be at least one cent per installment.");
        }

        var each = cents / count;
        var first = each + cents % count;
        return Enumerable.Range(1, count)
            .Select(number => (
                number,
                dates?[number - 1] ?? firstDate.AddMonths(number - 1),
                (number == 1 ? first : each) / 100m))
            .ToList();
    }
}
