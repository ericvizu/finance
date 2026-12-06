namespace Finance.Entities;

// Short name for a category, typed in the quick entry (e.g. "pdq" -> Pão de queijo).
// Unique per user across all categories; stored in lowercase.
public class CategoryAlias
{
    public Guid Id { get; set; } // PK

    public Guid CategoryId { get; set; } // FK from Category
    public Category Category { get; set; } = null!;

    // Same user as the category; kept here so the database can enforce one alias per user
    public Guid UserId { get; set; }

    public string Alias { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
