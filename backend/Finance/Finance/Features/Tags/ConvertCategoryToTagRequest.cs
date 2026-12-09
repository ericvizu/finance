using System.ComponentModel.DataAnnotations;

namespace Finance.Features.Tags;

// Turns a subcategory into a tag: its expenses and items go to TargetCategoryId and get the tag, its aliases move to
// the tag, and the subcategory is deleted (e.g. Comida > Coca-Cola -> tag "Coca" in Comida > Bebidas)
public record ConvertCategoryToTagRequest(
    // The expense category that receives the expenses; it also becomes the tag's default category
    [Required(ErrorMessage = "Target category is mandatory.")]
    Guid? TargetCategoryId,

    // Optional name of the tag; the category's name when not informed
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Tag name must be between 2 and 50 characters.")]
    string? Name = null
);
