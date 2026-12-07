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
}
