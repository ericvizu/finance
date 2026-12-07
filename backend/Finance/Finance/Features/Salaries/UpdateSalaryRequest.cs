using System.ComponentModel.DataAnnotations;

namespace Finance.Features.Salaries;

public record UpdateSalaryRequest(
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

    DateOnly? EndDate
);