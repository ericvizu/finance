using System.ComponentModel.DataAnnotations;

namespace Finance.Features.Payslips;

public record CreatePayslipRequest(
    [Required(ErrorMessage = "Salary ID is mandatory.")]
    Guid? SalaryId,

    // Reference month (the month worked)
    [Required(ErrorMessage = "Year is mandatory.")]
    [Range(2000, 2100, ErrorMessage = "Year must be between 2000 and 2100.")]
    int? Year,

    [Required(ErrorMessage = "Month is mandatory.")]
    [Range(1, 12, ErrorMessage = "Month must be between 1 and 12.")]
    int? Month,

    // Date the net is received: the date of the generated income
    [Required(ErrorMessage = "Pay date is mandatory.")]
    DateOnly? PayDate,

    // Account that receives the net
    [Required(ErrorMessage = "Account ID is mandatory.")]
    Guid? AccountId,

    [Required(ErrorMessage = "Gross amount is mandatory.")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Gross amount must be greater than zero.")]
    decimal? GrossAmount,

    // Optional: one of the user's categories of type Income, copied to the generated income
    Guid? CategoryId = null,

    // Earnings, deductions, advances and repayments (up to 30)
    IReadOnlyList<PayslipItemRequest>? Items = null
);
