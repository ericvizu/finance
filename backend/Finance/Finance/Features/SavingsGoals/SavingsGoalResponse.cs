namespace Finance.Features.SavingsGoals;

// One cofrinho: the goal and where it stands. Balance = the account balance (initial + incomes - expenses +
// transfers in - out); Remaining = what is left to reach the goal (0 when reached); Progress = Balance / goal in
// percent (can pass 100); SavedThisMonth = transfers in - out this month (Brasília). With a target date:
// MonthsLeft counts this month, and MonthlyNeeded = Remaining split by them (null without a date or when reached).
// Without a target amount (just saving): TargetAmount, Remaining and Progress are null and Reached is false
public record SavingsGoalResponse(
    Guid AccountId,
    string AccountName,
    decimal? TargetAmount,
    DateOnly? TargetDate,
    decimal Balance,
    decimal? Remaining,
    decimal? Progress,
    bool Reached,
    decimal SavedThisMonth,
    int? MonthsLeft,
    decimal? MonthlyNeeded,
    DateTime CreatedAt
);
