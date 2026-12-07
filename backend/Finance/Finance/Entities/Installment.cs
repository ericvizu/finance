namespace Finance.Entities;

// A purchase paid in installments ("4 de 6"): the purchase keeps the total and the number of installments,
// and each installment is an expense of the same account, one per month from the purchase date (so each one
// falls in the next invoice of a card)
public class Installment
{
    public Guid Id { get; set; } // PK

    public Guid UserId { get; set; } // FK from User
    public User User { get; set; } = null!;

    public Guid AccountId { get; set; } // FK from Account (usually a credit card)
    public Account Account { get; set; } = null!;

    public Guid? CategoryId { get; set; } // Optional FK from Category, copied to the installments
    public Category? Category { get; set; }

    public string Description { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public int Count { get; set; } // number of installments, 2 to 72
    public DateOnly FirstDate { get; set; } // purchase date: the first installment

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    // The installments, by number (1 to Count)
    public ICollection<Expense> Expenses { get; set; } = new List<Expense>();
}
