using Finance.Features.Invoices;

namespace Finance.Tests.Features.Invoices;

// Picpay: due on the 5th, closing 7 days before. Nubank: due on the 12th, closing 7 days before
public class InvoiceMonthsTests
{
    private static DateOnly D(string date) => DateOnly.Parse(date);
    private static (DateOnly, DateOnly) Inv(string closing, string due) => (D(closing), D(due));

    [Theory]
    [InlineData("2026-11-26", "2026-12-29", "2026-12-01")] // Picpay: 5 days in November, 28 in December
    [InlineData("2026-12-05", "2027-01-05", "2026-12-01")] // Nubank: 27 days in December, 4 in January
    [InlineData("2026-12-16", "2027-01-16", "2026-12-01")] // 16 days in December, 15 in January
    [InlineData("2026-12-17", "2027-01-17", "2027-01-01")] // 15 and 16: January
    public void MonthOf_IsTheMonthWithMostDaysOfThePeriod(string start, string closing, string month)
    {
        Assert.Equal(D(month), InvoiceMonths.MonthOf(D(start), D(closing)));
    }

    [Fact]
    public void MonthOf_GoesToTheLaterMonth_OnATie()
    {
        // 15/02 to 15/03: 14 days in February (15..28), 15 in March
        Assert.Equal(D("2027-03-01"), InvoiceMonths.MonthOf(D("2027-02-15"), D("2027-03-16")));
        // 17/04 to 17/05: 14 days in April (17..30), 16 in May
        Assert.Equal(D("2027-05-01"), InvoiceMonths.MonthOf(D("2027-04-17"), D("2027-05-17")));
        // 16/04 to 16/05: 15 days in April (16..30), 15 in May: a tie, May
        Assert.Equal(D("2027-05-01"), InvoiceMonths.MonthOf(D("2027-04-16"), D("2027-05-16")));
    }

    [Fact]
    public void Periods_FollowTheStoredInvoices_AndEstimateAroundThem()
    {
        var periods = InvoiceMonths.Periods(
            [Inv("2026-11-26", "2026-12-05"), Inv("2026-12-29", "2027-01-05")], 5, 7, D("2026-08-01"), D("2027-01-31"));

        // Stored: 26/10 (a month before the first closing) to 25/11 and 26/11 to 28/12, then estimated after
        Assert.Contains(periods, p => p.Start == D("2026-10-26") && p.Closing == D("2026-11-26"));
        Assert.Contains(periods, p => p.Start == D("2026-11-26") && p.Closing == D("2026-12-29"));
        Assert.Contains(periods, p => p.Start == D("2026-12-29") && p.Closing == D("2027-01-29"));
        // Estimated before, ending where the first stored one starts
        Assert.Contains(periods, p => p.Closing == D("2026-10-26"));
        // One after the other, with no gap
        for (var i = 1; i < periods.Count; i++)
        {
            Assert.Equal(periods[i - 1].Closing, periods[i].Start);
        }
        Assert.True(periods[0].Start <= D("2026-08-01"));
        Assert.True(periods[^1].Closing > D("2027-01-31"));
    }

    [Fact]
    public void Periods_AreEstimated_WhenTheCardHasNoInvoice()
    {
        var periods = InvoiceMonths.Periods([], 5, 7, D("2026-12-07"), D("2027-01-31"));

        Assert.Equal(D("2026-11-28"), periods[0].Start);
        Assert.Equal(D("2026-12-29"), periods[0].Closing);
        Assert.Equal(D("2027-01-05"), periods[0].Due);
        Assert.Equal(D("2027-01-29"), periods[1].Closing);
    }

    [Fact]
    public void InstallmentDates_PutOneInstallmentPerInvoice()
    {
        // Picpay with the real dates of the November and December invoices: the purchase of 28/11 is in the
        // invoice that closes on 29/12, so the 2nd installment goes to 29/12 (the next invoice), not to 28/12
        var dates = InvoiceMonths.InstallmentDates(
            [Inv("2026-11-26", "2026-12-05"), Inv("2026-12-29", "2027-01-05")], 5, 7, D("2026-11-28"), 4);

        Assert.Equal([D("2026-11-28"), D("2026-12-29"), D("2027-01-29"), D("2027-02-26")], dates);
    }

    [Fact]
    public void InstallmentDates_UseTheEstimate_WithoutInvoices()
    {
        var dates = InvoiceMonths.InstallmentDates([], 12, 7, D("2026-12-10"), 3);

        // Nubank: the purchase of 10/12 is in the invoice that closes on 05/01
        Assert.Equal([D("2026-12-10"), D("2027-01-05"), D("2027-02-05")], dates);
    }

    [Fact]
    public void Calendar_Month_TakesTheInvoiceOfTheMonthOfEachCard()
    {
        var picpay = Guid.NewGuid();
        var nubank = Guid.NewGuid();
        var calendar = new InvoiceCalendar([
            new InvoiceCalendar.Card(picpay, 5, 7, [Inv("2026-11-26", "2026-12-05"), Inv("2026-12-29", "2027-01-05")]),
            new InvoiceCalendar.Card(nubank, 12, 7, []),
        ]);

        var december = calendar.Month(2026, 12);

        Assert.Equal(D("2026-12-01"), december.From);
        Assert.Equal(D("2026-12-31"), december.To);
        Assert.Equal(2, december.Cards.Count);
        Assert.Contains(new CardPeriod(picpay, D("2026-11-26"), D("2026-12-28")), december.Periods);
        Assert.Contains(new CardPeriod(nubank, D("2026-12-05"), D("2027-01-04")), december.Periods);
    }

    [Fact]
    public void Calendar_InstallmentDates_IsNull_ForAnAccountThatIsNotACard()
    {
        Assert.Null(InvoiceCalendar.Empty.InstallmentDates(Guid.NewGuid(), D("2026-12-01"), 3));
    }
}
