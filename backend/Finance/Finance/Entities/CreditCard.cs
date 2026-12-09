namespace Finance.Entities;

// Settings of an account of type CreditCard (Nubank, Picpay): one per card, keyed by the account.
// The due day is fixed until the user changes it; the closing date isn't (the bank moves it), so only
// an estimate is kept: how many days before the due date the invoice usually closes
public class CreditCard
{
    public Guid AccountId { get; set; } // PK and FK from Account
    public Account Account { get; set; } = null!;

    public decimal CreditLimit { get; set; }
    public int DueDay { get; set; } // 1 to 31; 31 falls on the last day of shorter months
    public int ClosingDaysBeforeDue { get; set; } // e.g. 7: due on the 5th, closes around the 28th/29th
    public bool ClosingInBusinessDays { get; set; } // ClosingDaysBeforeDue counted in business days (4: the 29th or so)

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
