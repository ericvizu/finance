using Finance.Features.Invoices;

namespace Finance.Tests.Features.Invoices;

// Card due on the 5th, closing 7 days before; today is 07/12/2026 (open invoice: 29/12 to 05/01)
public class InvoiceScheduleTests
{
    private static readonly DateOnly Today = new(2026, 12, 7);

    private static (DateOnly, DateOnly) Inv(string closing, string due) => (DateOnly.Parse(closing), DateOnly.Parse(due));

    [Fact]
    public void Missing_CreatesTheOpenInvoice_WhenTheCardHasNothing()
    {
        var missing = InvoiceSchedule.Missing([], Today, null, null, 5, 7);

        Assert.Equal([Inv("2026-12-29", "2027-01-05")], missing);
    }

    [Fact]
    public void Missing_StartsFromTheOldestPurchase_UpToTheOpenInvoice()
    {
        var missing = InvoiceSchedule.Missing(
            [], Today, new DateOnly(2026, 10, 15), new DateOnly(2026, 12, 1), 5, 7);

        Assert.Equal(
            [Inv("2026-10-29", "2026-11-05"), Inv("2026-11-28", "2026-12-05"), Inv("2026-12-29", "2027-01-05")],
            missing);
    }

    [Fact]
    public void Missing_ReturnsNothing_WhenTheInvoicesAreUpToDate()
    {
        var missing = InvoiceSchedule.Missing(
            [Inv("2026-11-28", "2026-12-05"), Inv("2026-12-29", "2027-01-05")],
            Today, new DateOnly(2026, 11, 2), new DateOnly(2026, 12, 6), 5, 7);

        Assert.Empty(missing);
    }

    [Fact]
    public void Missing_AddsTheNextInvoices_WhenAPurchaseFallsAfterTheOpenOne()
    {
        // A purchase on the closing day already goes to the next invoice
        var missing = InvoiceSchedule.Missing(
            [Inv("2026-12-29", "2027-01-05")], Today, null, new DateOnly(2027, 1, 29), 5, 7);

        Assert.Equal([Inv("2027-01-29", "2027-02-05"), Inv("2027-02-26", "2027-03-05")], missing);
    }

    [Fact]
    public void Missing_AddsTheNextInvoices_WhenTimePassed()
    {
        var missing = InvoiceSchedule.Missing([Inv("2026-10-29", "2026-11-05")], Today, null, null, 5, 7);

        Assert.Equal([Inv("2026-11-28", "2026-12-05"), Inv("2026-12-29", "2027-01-05")], missing);
    }

    [Fact]
    public void Missing_AddsPreviousInvoices_WhenAPurchaseIsOlderThanTheFirstPeriod()
    {
        // The first invoice covers 29/11 to 28/12; a purchase on 10/11 needs the one closing 28/11
        var missing = InvoiceSchedule.Missing(
            [Inv("2026-12-29", "2027-01-05")], Today, new DateOnly(2026, 11, 10), null, 5, 7);

        Assert.Equal([Inv("2026-11-28", "2026-12-05")], missing);
    }

    [Fact]
    public void Missing_UsesTheCurrentDueDay_OnlyForNewInvoices()
    {
        // Due day changed from 5 to 10: the existing invoice keeps its dates
        var missing = InvoiceSchedule.Missing([Inv("2026-11-28", "2026-12-05")], Today, null, null, 10, 7);

        Assert.Equal([Inv("2027-01-03", "2027-01-10")], missing);
    }

    [Theory]
    [InlineData("2026-11-28", "2026-12-29", "2026-11-28")]
    [InlineData(null, "2026-12-29", "2026-11-29")]
    public void PeriodStart_IsThePreviousClosing_OrAMonthBefore(string? previous, string closing, string expected)
    {
        var start = InvoiceSchedule.PeriodStart(previous is null ? null : DateOnly.Parse(previous), DateOnly.Parse(closing));

        Assert.Equal(DateOnly.Parse(expected), start);
    }
}
