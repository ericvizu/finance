using System.ComponentModel.DataAnnotations;
using Finance.Enums;

namespace Finance.Features.Accounts;

public record UpdateAccountRequest(
    [Required(ErrorMessage = "Account name is mandatory.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Account name must be between 3 and 100 characters.")]
    string Name,

    // Optional: when null, the current initial balance is kept
    decimal? InitialBalance = null,

    // Optional: when null, the current type is kept
    [EnumDataType(typeof(AccountType), ErrorMessage = "Invalid account type.")]
    AccountType? Type = null,

    // Optional: when null, the current pix key is kept; empty removes it
    [StringLength(140, ErrorMessage = "Pix key must be up to 140 characters.")]
    string? PixKey = null
);