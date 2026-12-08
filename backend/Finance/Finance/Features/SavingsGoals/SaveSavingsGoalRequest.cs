using System.ComponentModel.DataAnnotations;

namespace Finance.Features.SavingsGoals;

// PUT api/SavingsGoal/{accountId}: creates the goal of the account or replaces it
public record SaveSavingsGoalRequest(
    [Required(ErrorMessage = "Target amount is mandatory.")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Target amount must be greater than zero.")]
    decimal? TargetAmount,

    // Optional: by when (any day of the month; only the month matters for how much to save per month)
    DateOnly? TargetDate = null
);
