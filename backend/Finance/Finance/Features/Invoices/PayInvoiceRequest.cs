using System.ComponentModel.DataAnnotations;

namespace Finance.Features.Invoices;

// Pays the invoice with a transfer from FromAccountId to the card. Amount: what is left when not informed
// (a smaller value is a partial payment); Date: today when not informed
public record PayInvoiceRequest(
    [Required(ErrorMessage = "Source account ID is mandatory.")]
    Guid? FromAccountId,

    [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than zero.")]
    decimal? Amount = null,

    DateOnly? Date = null,

    [StringLength(255, ErrorMessage = "Description cannot exceed 255 characters.")]
    string? Description = null
);
