using System.ComponentModel.DataAnnotations;
using Finance.Enums;

namespace Finance.Features.Imports;

// A row to import, with the account and category already picked (the preview's ids or the ones chosen on screen).
// Line is only for the error messages
public record ImportRowRequest(
    int Line,

    [Required(ErrorMessage = "Type is mandatory.")]
    CategoryType? Type,

    [Required(ErrorMessage = "Date is mandatory.")]
    DateOnly? Date,

    [Required(ErrorMessage = "Amount is mandatory.")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than zero.")]
    decimal? Amount,

    [Required(ErrorMessage = "Account ID is mandatory.")]
    Guid? AccountId,

    [StringLength(255, ErrorMessage = "Description cannot exceed 255 characters.")]
    string? Description = null,

    Guid? CategoryId = null
);
