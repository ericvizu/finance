using System.ComponentModel.DataAnnotations;

namespace Finance.Features.Transfers;

// Both accounts must be the user's, different from each other and not of type Person
public record CreateTransferRequest(
    [Required(ErrorMessage = "Source account ID is mandatory.")]
    Guid? FromAccountId,

    [Required(ErrorMessage = "Destination account ID is mandatory.")]
    Guid? ToAccountId,

    [Required(ErrorMessage = "Amount is mandatory.")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than zero.")]
    decimal? Amount,

    [Required(ErrorMessage = "The date of the transfer is mandatory.")]
    DateOnly? Date,

    [StringLength(255, ErrorMessage = "Description cannot exceed 255 characters.")]
    string Description
);
