using Finance.Enums;

namespace Finance.Entities;

public class Category
{
    public Guid Id { get; set; } // PK

    public Guid UserId { get; set; } // FK from User
    public User User { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public CategoryType Type { get; set; } // Expense or Income

    // Group this category belongs to (e.g. Comida -> Mercado); null for groups and standalone categories.
    // Only one level: a group can't be inside another group
    public Guid? ParentId { get; set; }
    public Category? Parent { get; set; }
    public ICollection<Category> Children { get; set; } = new List<Category>();

    // Hex color like "#d1495b"; the screens paint subcategories with their group's color
    public string? Color { get; set; }

    public ICollection<CategoryAlias> Aliases { get; set; } = new List<CategoryAlias>();

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
