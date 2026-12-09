using System.ComponentModel.DataAnnotations;

namespace Finance.Features.Salaries;

public record CreateSalaryRequest(
    [Required(ErrorMessage = "Salary name is mandatory.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Salary name must be between 3 and 100 characters.")]
    string Name,

    [Required(ErrorMessage = "Gross amount is mandatory.")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Gross amount must be greater than zero.")]
    decimal? GrossAmount,

    [Required(ErrorMessage = "Net amount is mandatory.")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Net amount must be greater than zero.")]
    decimal? NetAmount,

    [Required(ErrorMessage = "Start date is mandatory.")]
    DateOnly? StartDate,

    DateOnly? EndDate,

    // Optional, together: where and on which day the net is received. The salary then generates each month's
    // payslip and its income (the net) by itself, through a recurring income linked to it
    Guid? AccountId = null,

    [Range(1, 31, ErrorMessage = "Pay day must be between 1 and 31.")]
    int? PayDay = null,

    // Optional: one of the user's categories of type Income
    Guid? CategoryId = null
);