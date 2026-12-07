namespace Finance.Entities;

// Money moved from one of the user's accounts to another (e.g. saving into the piggy bank, paying the
// card with the checking account): it changes both balances but is neither an expense nor an income
public class Transfer
{
    public Guid Id { get; set; } // PK

    public Guid UserId { get; set; } // FK from User
    public User User { get; set; } = null!;

    public Guid FromAccountId { get; set; } // FK from Account: where the money left
    public Account FromAccount { get; set; } = null!;

    public Guid ToAccountId { get; set; } // FK from Account: where the money arrived
    public Account ToAccount { get; set; } = null!;

    public Guid? InvoiceId { get; set; } // Optional FK from Invoice: the transfer pays (part of) this invoice
    public Invoice? Invoice { get; set; }

    public decimal Amount { get; set; }
    public DateOnly Date { get; set; }
    public string Description { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
