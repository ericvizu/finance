using System.ComponentModel.DataAnnotations;
using Finance.Features.Categories;

namespace Finance.Features.Tags;

public record SaveTagRequest(
    [Required(ErrorMessage = "Tag name is mandatory.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Tag name must be between 2 and 50 characters.")]
    string Name,

    // Optional other names for the quick entry, e.g. ["coca-cola"]; unique among the user's tags and categories
    [ValidAliases]
    IReadOnlyList<string>? Aliases = null,

    // Optional expense category used when the tag is typed without one ("5 coca" -> Comida > Bebidas)
    Guid? DefaultCategoryId = null
);
