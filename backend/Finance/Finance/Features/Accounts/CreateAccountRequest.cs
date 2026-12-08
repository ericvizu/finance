using System.ComponentModel.DataAnnotations;
using Finance.Enums;

namespace Finance.Features.Accounts;

public record CreateAccountRequest(
    [Required(ErrorMessage = "Account name is mandatory.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Account name must be between 3 and 100 characters.")]
    string Name,

    // Optional: balance the account already had when added to the app (defaults to 0, can be negative)
    decimal? InitialBalance = null,

    // Optional, sent as text: "Bank" (default), "CreditCard", "Cash" or "Person"
    [EnumDataType(typeof(AccountType), ErrorMessage = "Invalid account type.")]
    AccountType? Type = null,

    // Optional: where to send the pix (mostly for person accounts)
    [StringLength(140, ErrorMessage = "Pix key must be up to 140 characters.")]
    string? PixKey = null
);