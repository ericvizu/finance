using System.ComponentModel.DataAnnotations;

namespace Finance.Features.Expenses;

// One part of a mixed purchase: its category, amount and an optional note (e.g. "Monster")
public record ExpenseItemRequest(
    // Must be one of the user's categories of type Expense
    [Required(ErrorMessage = "Item category is mandatory.")]
    Guid? CategoryId,

    [Required(ErrorMessage = "Item amount is mandatory.")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Item amount must be greater than zero.")]
    decimal? Amount,

    [StringLength(255, ErrorMessage = "Item description cannot exceed 255 characters.")]
    string? Description = null,

    // Optional tag of the item (Coca), one of the user's tags
    Guid? TagId = null,

    // Optional: how many units of the item (2 Cocas); empty is 1
    [Range(1, 999, ErrorMessage = "Quantity must be between 1 and 999.")]
    int? Quantity = null
);
