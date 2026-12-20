namespace Finance.Features.SavingsGoals;

// A goal with what its account has: the balance and the transfers of the month, added up by the database
public record SavingsGoalRow(
    Guid AccountId,
    string AccountName,
    decimal? TargetAmount,
    DateOnly? TargetDate,
    DateTime CreatedAt,
    decimal Balance,
    decimal SavedThisMonth
);
