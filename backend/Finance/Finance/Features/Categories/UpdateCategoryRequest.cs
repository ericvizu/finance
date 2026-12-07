using System.ComponentModel.DataAnnotations;

namespace Finance.Features.Categories;

// The type can't be changed: transactions already classified would end up with a category of the wrong type
public record UpdateCategoryRequest(
    [Required(ErrorMessage = "Category name is mandatory.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Category name must be between 2 and 100 characters.")]
    string Name,

    // Replaces the category's aliases ([] removes all); when null, the current aliases are kept
    [ValidAliases]
    IReadOnlyList<string>? Aliases = null,

    // Group and color are replaced by what is sent: null takes the category out of its group / removes the color
    Guid? ParentId = null,

    [RegularExpression("^#[0-9a-fA-F]{6}$", ErrorMessage = "Color must be a hex value like #d1495b.")]
    string? Color = null
);
