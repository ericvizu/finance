using Finance.Enums;

namespace Finance.Entities;

public class Category
{
    public Guid Id { get; set; } // PK

    public Guid UserId { get; set; } // FK from User
    public User User { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public CategoryType Type { get; set; } // Expense or Income

    public ICollection<CategoryAlias> Aliases { get; set; } = new List<CategoryAlias>();

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
