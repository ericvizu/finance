using System.ComponentModel.DataAnnotations;

namespace Finance.Features.Expenses;

public record UpdateExpenseRequest(
    [Required(ErrorMessage = "Account ID is mandatory.")]
    Guid? AccountId,

    [Required(ErrorMessage = "Amount is mandatory.")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than zero.")]
    decimal? Amount,

    [Required(ErrorMessage = "The date of the expense is mandatory.")]
    DateOnly? Date,

    [StringLength(255, ErrorMessage = "Description cannot exceed 255 characters.")]
    string Description,

    // Optional: must be one of the user's categories of type Expense. Leave empty when the expense has items
    Guid? CategoryId = null,

    // Replaces the items ([] removes them all); when null, the current items are kept
    // (and must still add up to the amount)
    IReadOnlyList<ExpenseItemRequest>? Items = null,

    // Optional tag (what was bought, e.g. Coca). Leave empty when the expense has items: each item has its own
    Guid? TagId = null,

    // Optional: how many units were bought (3 pães de queijo). Leave empty when the expense has items: each item has its own; empty is 1
    [Range(1, 999, ErrorMessage = "Quantity must be between 1 and 999.")]
    int? Quantity = null
);