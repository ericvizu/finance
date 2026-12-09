namespace Finance.Entities;

// What a purchase is (Coca, Monster), apart from the category (where the money goes): an expense, or an item of a
// mixed purchase, has at most one tag. The Transactions screen filters by tags and sums only what has them
public class Tag
{
    public Guid Id { get; set; } // PK

    public Guid UserId { get; set; } // FK from User
    public User User { get; set; } = null!;

    // Unique per user, also among the names and aliases of the categories (the quick entry finds both)
    public string Name { get; set; } = string.Empty;

    // Optional: the category used when the tag is typed without one ("5 coca" -> Comida > Bebidas)
    public Guid? DefaultCategoryId { get; set; }
    public Category? DefaultCategory { get; set; }

    public ICollection<TagAlias> Aliases { get; set; } = new List<TagAlias>();

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
