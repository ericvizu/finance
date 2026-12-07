namespace Finance.Features.Refunds;

// A refund with the expense it belongs to. Remaining = what of that expense can still be refunded
public record RefundResponse(
    Guid Id,
    Guid ExpenseId,
    string ExpenseDescription,
    decimal ExpenseAmount,
    Guid AccountId,
    decimal Amount,
    DateOnly Date,
    string Description,
    decimal Remaining,
    DateTime CreatedAt
);
