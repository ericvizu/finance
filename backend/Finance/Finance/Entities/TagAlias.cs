namespace Finance.Entities;

// Other name of a tag, typed in the quick entry (e.g. "coca-cola" -> Coca). Lowercase, like the category aliases
public class TagAlias
{
    public Guid Id { get; set; } // PK

    public Guid TagId { get; set; } // FK from Tag
    public Tag Tag { get; set; } = null!;

    // Same user as the tag; kept here so the database can enforce one alias per user
    public Guid UserId { get; set; }

    public string Alias { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
