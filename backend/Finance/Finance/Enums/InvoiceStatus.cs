namespace Finance.Enums;

// Where an invoice stands, from its dates and payments (not stored):
// Open = still receiving purchases (before the closing date); Closed = closed with something left to pay;
// Paid = closed and paid in full (or with nothing to pay)
public enum InvoiceStatus
{
    Open,
    Closed,
    Paid
}
