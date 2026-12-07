using System.ComponentModel.DataAnnotations;

namespace Finance.Features.Invoices;

// The real dates the bank shows: the closing must stay between the closings of the previous and next invoices
public record UpdateInvoiceRequest(
    [Required(ErrorMessage = "Closing date is mandatory.")]
    DateOnly? ClosingDate,

    [Required(ErrorMessage = "Due date is mandatory.")]
    DateOnly? DueDate
);
