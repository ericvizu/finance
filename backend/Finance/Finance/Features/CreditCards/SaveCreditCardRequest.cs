using System.ComponentModel.DataAnnotations;

namespace Finance.Features.CreditCards;

// PUT api/CreditCard/{accountId}: creates the settings of the card or replaces them
public record SaveCreditCardRequest(
    [Required(ErrorMessage = "Credit limit is mandatory.")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Credit limit must be greater than zero.")]
    decimal? CreditLimit,

    // 31 falls on the last day of shorter months
    [Required(ErrorMessage = "Due day is mandatory.")]
    [Range(1, 31, ErrorMessage = "Due day must be between 1 and 31.")]
    int? DueDay,

    // Estimate only: the bank moves the real closing date (item 23 lets each invoice have its own)
    [Required(ErrorMessage = "Closing days before due is mandatory.")]
    [Range(1, 28, ErrorMessage = "Closing days before due must be between 1 and 28.")]
    int? ClosingDaysBeforeDue,

    // Optional (false): count ClosingDaysBeforeDue in business days, skipping weekends and the bank holidays
    bool? ClosingInBusinessDays = null
);
