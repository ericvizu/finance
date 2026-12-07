using System.ComponentModel.DataAnnotations;

namespace Finance.Features.Refunds;

// The expense stays the same; the refunds of an expense together stay at most its amount
public record UpdateRefundRequest(
    [Required(ErrorMessage = "Amount is mandatory.")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than zero.")]
    decimal? Amount,

    [Required(ErrorMessage = "The date of the refund is mandatory.")]
    DateOnly? Date,

    [Required(ErrorMessage = "Account ID is mandatory.")]
    Guid? AccountId,

    [StringLength(255, ErrorMessage = "Description cannot exceed 255 characters.")]
    string? Description = null
);
