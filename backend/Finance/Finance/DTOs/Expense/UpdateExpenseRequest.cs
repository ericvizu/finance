using System.ComponentModel.DataAnnotations;

namespace Finance.DTOs.Expense;

public record UpdateExpenseRequest(
    [Required(ErrorMessage = "Account ID is mandatory.")]
    Guid? AccountId,

    [Required(ErrorMessage = "Amount is mandatory.")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than zero.")]
    decimal? Amount,

    [Required(ErrorMessage = "The date of the expense is mandatory.")]
    DateOnly? DateSpent,

    [StringLength(255, ErrorMessage = "Description cannot exceed 255 characters.")]
    string Description
);