using System.ComponentModel.DataAnnotations;

namespace Finance.Features.Payslips;

// The salary of a payslip doesn't change; everything else does
public record UpdatePayslipRequest(
    [Required(ErrorMessage = "Year is mandatory.")]
    [Range(2000, 2100, ErrorMessage = "Year must be between 2000 and 2100.")]
    int? Year,

    [Required(ErrorMessage = "Month is mandatory.")]
    [Range(1, 12, ErrorMessage = "Month must be between 1 and 12.")]
    int? Month,

    [Required(ErrorMessage = "Pay date is mandatory.")]
    DateOnly? PayDate,

    [Required(ErrorMessage = "Account ID is mandatory.")]
    Guid? AccountId,

    [Required(ErrorMessage = "Gross amount is mandatory.")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Gross amount must be greater than zero.")]
    decimal? GrossAmount,

    Guid? CategoryId = null,

    // Without the list the lines stay as they are; [] removes all of them
    IReadOnlyList<PayslipItemRequest>? Items = null
);
