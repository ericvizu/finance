using System.ComponentModel.DataAnnotations;

namespace Finance.Features.RecurringIncomes;

// Changes apply to the months not generated yet
public record UpdateRecurringIncomeRequest(
    [Required(ErrorMessage = "Description is mandatory.")]
    [StringLength(255, MinimumLength = 1, ErrorMessage = "Description must be between 1 and 255 characters.")]
    string Description,

    // Day of the month the income falls on; in shorter months, the last day
    [Required(ErrorMessage = "Day of month is mandatory.")]
    [Range(1, 31, ErrorMessage = "Day of month must be between 1 and 31.")]
    int? DayOfMonth,

    [Required(ErrorMessage = "Account ID is mandatory.")]
    Guid? AccountId,

    // First month (any day of it); the generation starts here
    [Required(ErrorMessage = "Start month is mandatory.")]
    DateOnly? StartMonth,

    // Mandatory unless SalaryId is informed (then the payslip computes the net)
    [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than zero.")]
    decimal? Amount = null,

    // Optional: one of the user's categories of type Income
    Guid? CategoryId = null,

    // Optional: generates this salary's payslip every month instead of a plain income
    Guid? SalaryId = null,

    // Optional last month (any day of it); empty = no end
    DateOnly? EndMonth = null
);
