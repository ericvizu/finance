using System.ComponentModel.DataAnnotations;
using Finance.Helpers;

namespace Finance.DTOs.Category;

// Alias list of a category: at most 10, each with 1 to 30 characters (counted after normalizing).
// Spaces between words are allowed ("pao de queijo"): the quick entry matches the whole alias, uninterrupted
[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Property)]
public class ValidAliasesAttribute : ValidationAttribute
{
    public const int MaxAliases = 10;

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is not IEnumerable<string?> aliases)
        {
            return ValidationResult.Success;
        }

        var memberNames = validationContext.MemberName is null ? null : new[] { validationContext.MemberName };
        var list = aliases.ToList();

        if (list.Count > MaxAliases)
        {
            return new ValidationResult($"A category can have at most {MaxAliases} aliases.", memberNames);
        }

        foreach (var alias in list)
        {
            var normalized = alias is null ? string.Empty : AliasNormalizer.Normalize(alias);
            if (normalized.Length == 0 || normalized.Length > AliasNormalizer.MaxLength)
            {
                return new ValidationResult(
                    $"Each alias must have 1 to {AliasNormalizer.MaxLength} characters.", memberNames);
            }
        }

        return ValidationResult.Success;
    }
}
