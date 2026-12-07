namespace Finance.Entities;

// One invoice of a credit card, by closing cycle (not by calendar month). It's born from the card's
// estimate and keeps its own dates, which can be adjusted to the real ones the bank shows; changing the
// card's due day only affects invoices created afterwards. Its purchases come from the dates: the card's
// expenses from the previous invoice's closing up to the day before its own closing
public class Invoice
{
    public Guid Id { get; set; } // PK

    public Guid AccountId { get; set; } // FK from Account (the card)
    public Account Account { get; set; } = null!;

    public DateOnly ClosingDate { get; set; } // purchases on this day already go to the next invoice
    public DateOnly DueDate { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
