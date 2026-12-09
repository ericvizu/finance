namespace Finance.Features.Invoices;

public interface IInvoicePeriodService
{
    // The user's cards with their invoices, loaded once to answer for many months
    Task<InvoiceCalendar> GetCalendarAsync(Guid userId);
}
