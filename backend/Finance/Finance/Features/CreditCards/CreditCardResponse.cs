namespace Finance.Features.CreditCards;

// The card settings plus the estimated dates of the invoice open today (the one today's purchases go to)
public record CreditCardResponse(
    Guid AccountId,
    string AccountName,
    decimal CreditLimit,
    int DueDay,
    int ClosingDaysBeforeDue,
    DateOnly EstimatedClosingDate,
    DateOnly EstimatedDueDate
);
