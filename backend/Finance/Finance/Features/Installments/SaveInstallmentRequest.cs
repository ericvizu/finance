using System.ComponentModel.DataAnnotations;

namespace Finance.Features.Installments;

// A purchase in installments (creates or replaces it): the total is split into Count installments, one per
// month from the purchase date; the cents that don't split evenly go to the first one
public record SaveInstallmentRequest(
    [Required(ErrorMessage = "Account ID is mandatory.")]
    Guid? AccountId,

    [Required(ErrorMessage = "Total amount is mandatory.")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Total amount must be greater than zero.")]
    decimal? TotalAmount,

    [Required(ErrorMessage = "Number of installments is mandatory.")]
    [Range(2, 72, ErrorMessage = "Number of installments must be between 2 and 72.")]
    int? Count,

    [Required(ErrorMessage = "The date of the purchase is mandatory.")]
    DateOnly? FirstDate,

    [StringLength(255, ErrorMessage = "Description cannot exceed 255 characters.")]
    string Description,

    // Optional: must be one of the user's categories of type Expense
    Guid? CategoryId = null
);
