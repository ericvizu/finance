using System.ComponentModel.DataAnnotations;
using Finance.Enums;

namespace Finance.DTOs.Category;

public record CreateCategoryRequest(
    [Required(ErrorMessage = "Category name is mandatory.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Category name must be between 2 and 100 characters.")]
    string Name,

    // Sent as text: "Expense" or "Income"
    [Required(ErrorMessage = "Category type is mandatory.")]
    CategoryType? Type,

    // Optional short names for the quick entry, e.g. ["pdq"]; unique among all the user's categories
    [ValidAliases]
    IReadOnlyList<string>? Aliases = null
);
