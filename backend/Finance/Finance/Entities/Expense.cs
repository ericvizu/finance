namespace Finance.Entities;

public class Expense
{
    public Guid Id { get; set; } // PK
    
    public Guid UserId { get; set; } // FK from User
    public User User { get; set; } = null!;
    
    public Guid AccountId { get; set; } // FK from Account
    public Account Account { get; set; } = null!;
    
    public Guid? CategoryId { get; set; } // Optional FK from Category
    public Category? Category { get; set; }
    
    public decimal Amount { get; set; }
    public DateOnly Date { get; set; }
    public string Description { get; set; } = string.Empty;
    
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    // Only an installment of a purchase (see Installment): the purchase and which installment this is (1 to Count)
    public Guid? InstallmentId { get; set; }
    public Installment? Installment { get; set; }
    public int? InstallmentNumber { get; set; }

    // Optional split by category (mixed purchase); empty for a regular expense
    public ICollection<ExpenseItem> Items { get; set; } = new List<ExpenseItem>();
}