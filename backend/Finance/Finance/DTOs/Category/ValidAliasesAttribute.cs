using System.ComponentModel.DataAnnotations;
using Finance.Helpers;

namespace Finance.DTOs.Category;

// Alias list of a category: at most 10, each with 1 to 30 characters and no spaces
// (the quick entry reads "pdq 12,50" as alias + amount, so an alias can't contain a space)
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
            var trimmed = alias?.Trim() ?? string.Empty;
            if (trimmed.Length == 0 || trimmed.Length > AliasNormalizer.MaxLength || trimmed.Any(char.IsWhiteSpace))
            {
                return new ValidationResult(
                    $"Each alias must have 1 to {AliasNormalizer.MaxLength} characters, without spaces.", memberNames);
            }
        }

        return ValidationResult.Success;
    }
}
