using Finance.Enums;

namespace Finance.Features.Invoices;

// An invoice with its totals: the card's expenses from PeriodStart up to the day before ClosingDate,
// minus its incomes in the same period (refunds); Paid adds up the transfers that pay it
public record InvoiceResponse(
    Guid Id,
    Guid AccountId,
    string AccountName,
    DateOnly PeriodStart, // the previous invoice's closing (an estimate for the first one)
    DateOnly ClosingDate,
    DateOnly DueDate,
    InvoiceStatus Status,
    decimal Purchases,
    decimal Refunds,
    decimal Total, // Purchases - Refunds
    decimal Paid,
    decimal Remaining, // Total - Paid (negative when paid more than the total)
    int PurchaseCount
);
