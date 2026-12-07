namespace Finance.Features.Installments;

// A purchase in installments with where it stands today: CurrentNumber installments already dated (today or
// before) out of Count, what they add up to (Paid) and what is still to come (Remaining)
public record InstallmentResponse(
    Guid Id,
    Guid AccountId,
    string AccountName,
    Guid? CategoryId,
    string? CategoryName,
    string Description,
    decimal TotalAmount,
    int Count,
    decimal InstallmentAmount, // the value of each installment (the first one may have a few cents more)
    DateOnly FirstDate,
    DateOnly LastDate,
    int CurrentNumber, // 0 while the purchase date is still ahead; Count once finished
    decimal Paid,
    decimal Remaining,
    DateTime CreatedAt,
    IReadOnlyList<InstallmentItemResponse> Installments
);

// One installment: the expense it became, its number and date
public record InstallmentItemResponse(Guid ExpenseId, int Number, DateOnly Date, decimal Amount);
