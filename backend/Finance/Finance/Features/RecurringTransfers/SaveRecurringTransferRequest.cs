using System.ComponentModel.DataAnnotations;

namespace Finance.Features.RecurringTransfers;

// Create and update; on update the changes apply to the months not generated yet
public record SaveRecurringTransferRequest(
    [Required(ErrorMessage = "Description is mandatory.")]
    [StringLength(255, MinimumLength = 1, ErrorMessage = "Description must be between 1 and 255 characters.")]
    string Description,

    // Day of the month the transfer falls on; in shorter months, the last day
    [Required(ErrorMessage = "Day of month is mandatory.")]
    [Range(1, 31, ErrorMessage = "Day of month must be between 1 and 31.")]
    int? DayOfMonth,

    // Where the money leaves and where it arrives: two different accounts of the user, of type Bank or Cash
    [Required(ErrorMessage = "From account ID is mandatory.")]
    Guid? FromAccountId,

    [Required(ErrorMessage = "To account ID is mandatory.")]
    Guid? ToAccountId,

    // First month (any day of it); the generation starts here
    [Required(ErrorMessage = "Start month is mandatory.")]
    DateOnly? StartMonth,

    // A fixed amount each month, or empty with RecurringIncomeId: each month the amount of the income that recurring
    // income generated (e.g. the salary's net). Exactly one of the two
    [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than zero.")]
    decimal? Amount = null,

    Guid? RecurringIncomeId = null,

    // Optional last month (any day of it); empty = no end
    DateOnly? EndMonth = null
);
