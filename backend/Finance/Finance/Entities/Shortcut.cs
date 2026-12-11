using Finance.Enums;

namespace Finance.Entities;

// A ready-made entry that repeats (Coca no Picpay, 8,75): one click fills the quick entry with it, dated today.
// The amount may be left empty for entries that change every time (Uber), so only the amount is typed
public class Shortcut
{
    public Guid Id { get; set; } // PK

    public Guid UserId { get; set; } // FK from User
    public User User { get; set; } = null!;

    // Unique per user ("Coca Picpay")
    public string Name { get; set; } = string.Empty;

    // Expense or income (the categories have the same two types)
    public CategoryType Type { get; set; }

    public Guid AccountId { get; set; }
    public Account Account { get; set; } = null!;

    public Guid? CategoryId { get; set; }
    public Category? Category { get; set; }

    // Only expenses have a tag
    public Guid? TagId { get; set; }
    public Tag? Tag { get; set; }

    public decimal? Amount { get; set; }
    public string Description { get; set; } = string.Empty;

    // Order of the buttons (0 first)
    public int Position { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
