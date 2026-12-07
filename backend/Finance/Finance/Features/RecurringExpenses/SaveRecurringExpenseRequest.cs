using System.ComponentModel.DataAnnotations;

namespace Finance.Features.RecurringExpenses;

// Create and update; on update the changes apply to the months not generated yet
public record SaveRecurringExpenseRequest(
    [Required(ErrorMessage = "Description is mandatory.")]
    [StringLength(255, MinimumLength = 1, ErrorMessage = "Description must be between 1 and 255 characters.")]
    string Description,

    // Default amount of each month's expense (the generated expense can be adjusted afterwards)
    [Required(ErrorMessage = "Amount is mandatory.")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than zero.")]
    decimal? Amount,

    // Day of the month the expense falls on; in shorter months, the last day
    [Required(ErrorMessage = "Day of month is mandatory.")]
    [Range(1, 31, ErrorMessage = "Day of month must be between 1 and 31.")]
    int? DayOfMonth,

    // How it is paid: one of the user's accounts (a credit card's account puts it on the invoice)
    [Required(ErrorMessage = "Account ID is mandatory.")]
    Guid? AccountId,

    // First month (any day of it); the generation starts here
    [Required(ErrorMessage = "Start month is mandatory.")]
    DateOnly? StartMonth,

    // Optional: one of the user's categories of type Expense
    Guid? CategoryId = null,

    // Optional last month (any day of it); empty = no end
    DateOnly? EndMonth = null
);
