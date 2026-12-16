namespace Finance.Entities;

// Part of a mixed purchase (e.g. Monster + pão de queijo in one card charge): each item has its own
// category and amount, and the items of an expense add up exactly to the expense total
public class ExpenseItem
{
    public Guid Id { get; set; } // PK

    public Guid ExpenseId { get; set; } // FK from Expense
    public Expense Expense { get; set; } = null!;

    public Guid? CategoryId { get; set; } // FK from Category; null only if the category is deleted later
    public Category? Category { get; set; }

    public Guid? TagId { get; set; } // Optional FK from Tag: what this item is (Coca)
    public Tag? Tag { get; set; }

    public decimal Amount { get; set; }

    // How many units of the item (2 Cocas); 1 when not informed
    public int Quantity { get; set; } = 1;

    public string? Description { get; set; }
}
