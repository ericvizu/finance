using Finance.Features.CreditCards;

namespace Finance.Tests.Features.CreditCards;

public class InvoiceDatesTests
{
    [Theory]
    // Due on the 5th, closes 7 days before: the Picpay of the spreadsheet (closed 29/12, due 05/01)
    [InlineData("2026-12-07", 5, 7, "2026-12-29", "2027-01-05")]
    // The closing day already belongs to the next invoice
    [InlineData("2026-12-29", 5, 7, "2027-01-29", "2027-02-05")]
    [InlineData("2026-12-28", 5, 7, "2026-12-29", "2027-01-05")]
    // Closing in the same month as the due date
    [InlineData("2026-12-01", 20, 7, "2026-12-13", "2026-12-20")]
    [InlineData("2026-12-13", 20, 7, "2027-01-13", "2027-01-20")]
    // Day 31 falls on the last day of shorter months (February has 28 days in 2027)
    [InlineData("2027-02-10", 31, 10, "2027-02-18", "2027-02-28")]
    [InlineData("2027-04-25", 31, 10, "2027-05-21", "2027-05-31")]
    public void OpenInvoice_ReturnsTheFirstInvoiceClosingAfterToday(
        string today, int dueDay, int closingDays, string expectedClosing, string expectedDue)
    {
        var (closing, due) = InvoiceDates.OpenInvoice(DateOnly.Parse(today), dueDay, closingDays);

        Assert.Equal(DateOnly.Parse(expectedClosing), closing);
        Assert.Equal(DateOnly.Parse(expectedDue), due);
    }

    [Theory]
    [InlineData("2026-12-29", "2027-01-05", 5, 7, "2027-01-29", "2027-02-05")]
    // Day 31 falls on 28/02
    [InlineData("2027-01-21", "2027-01-31", 31, 10, "2027-02-18", "2027-02-28")]
    // The due day changed: February's dates (closing 04/01) wouldn't come after the last invoice, so March
    [InlineData("2027-01-04", "2027-01-31", 1, 28, "2027-02-01", "2027-03-01")]
    public void NextAfter_ReturnsTheInvoiceDueTheFollowingMonth(
        string closing, string due, int dueDay, int closingDays, string expectedClosing, string expectedDue)
    {
        var next = InvoiceDates.NextAfter(DateOnly.Parse(closing), DateOnly.Parse(due), dueDay, closingDays);

        Assert.Equal((DateOnly.Parse(expectedClosing), DateOnly.Parse(expectedDue)), next);
    }

    [Theory]
    [InlineData("2026-12-29", "2027-01-05", 5, 7, "2026-11-28", "2026-12-05")]
    // December's dates (closing 30/12) wouldn't come before the first invoice, so November
    [InlineData("2026-12-29", "2027-01-05", 31, 1, "2026-11-29", "2026-11-30")]
    public void PreviousBefore_ReturnsTheInvoiceDueThePreviousMonth(
        string closing, string due, int dueDay, int closingDays, string expectedClosing, string expectedDue)
    {
        var previous = InvoiceDates.PreviousBefore(DateOnly.Parse(closing), DateOnly.Parse(due), dueDay, closingDays);

        Assert.Equal((DateOnly.Parse(expectedClosing), DateOnly.Parse(expectedDue)), previous);
    }

    // Picpay closing 4 business days before the 5th: Tuesday 05/01 → 29/12 (skips the weekend and New Year's Day)
    [Fact]
    public void OpenInvoice_CountsBusinessDays_WhenTheRuleSaysSo()
    {
        var rule = new ClosingRule(4, InBusinessDays: true);

        var (closing, due) = InvoiceDates.OpenInvoice(new DateOnly(2026, 12, 7), 5, rule);

        Assert.Equal(new DateOnly(2026, 12, 29), closing);
        Assert.Equal(new DateOnly(2027, 1, 5), due);
    }

    // The next ones follow the same rule: 05/02/2027 is a Friday, so 4 business days before is Monday 01/02
    [Fact]
    public void NextAfter_CountsBusinessDays_WhenTheRuleSaysSo()
    {
        var rule = new ClosingRule(4, InBusinessDays: true);

        var (closing, due) = InvoiceDates.NextAfter(new DateOnly(2026, 12, 29), new DateOnly(2027, 1, 5), 5, rule);

        Assert.Equal(new DateOnly(2027, 2, 1), closing);
        Assert.Equal(new DateOnly(2027, 2, 5), due);
    }

    [Fact]
    public void ClosingRule_FromAnInt_CountsCalendarDays()
    {
        ClosingRule rule = 7;

        Assert.False(rule.InBusinessDays);
        Assert.Equal(new DateOnly(2026, 11, 28), rule.ClosingFor(new DateOnly(2026, 12, 5)));
    }
}
