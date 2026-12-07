using System.ComponentModel.DataAnnotations;
using Finance.Enums;

namespace Finance.Features.Categories;

public record CreateCategoryRequest(
    [Required(ErrorMessage = "Category name is mandatory.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Category name must be between 2 and 100 characters.")]
    string Name,

    // Sent as text: "Expense" or "Income"
    [Required(ErrorMessage = "Category type is mandatory.")]
    CategoryType? Type,

    // Optional short names for the quick entry, e.g. ["pdq"]; unique among all the user's categories
    [ValidAliases]
    IReadOnlyList<string>? Aliases = null,

    // Optional group (a category of the same type that isn't inside another group)
    Guid? ParentId = null,

    // Optional hex color, e.g. "#d1495b" (used for groups)
    [RegularExpression("^#[0-9a-fA-F]{6}$", ErrorMessage = "Color must be a hex value like #d1495b.")]
    string? Color = null
);
