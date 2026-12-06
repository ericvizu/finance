using System.ComponentModel.DataAnnotations;

namespace Finance.DTOs.Account;

public record CreateAccountRequest(
    [Required(ErrorMessage = "Account name is mandatory.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Account name must be between 3 and 100 characters.")]
    string Name,

    // Optional: balance the account already had when added to the app (defaults to 0, can be negative)
    decimal? InitialBalance = null
);