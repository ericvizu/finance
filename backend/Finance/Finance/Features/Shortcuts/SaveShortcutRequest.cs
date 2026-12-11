using System.ComponentModel.DataAnnotations;
using Finance.Enums;

namespace Finance.Features.Shortcuts;

public record SaveShortcutRequest(
    [Required(ErrorMessage = "Shortcut name is mandatory.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Shortcut name must be between 2 and 50 characters.")]
    string Name,

    [Required(ErrorMessage = "Type is mandatory.")]
    CategoryType? Type,

    [Required(ErrorMessage = "Account is mandatory.")]
    Guid? AccountId,

    // Optional; must be of the shortcut's type
    Guid? CategoryId = null,

    // Optional, only for expenses
    Guid? TagId = null,

    // Optional: empty means it is typed each time (Uber)
    [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than zero.")]
    decimal? Amount = null,

    [StringLength(255, ErrorMessage = "Description cannot exceed 255 characters.")]
    string? Description = null
);
