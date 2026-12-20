using System.ComponentModel.DataAnnotations;

namespace Finance.Features.SavingsGoals;

// PUT api/SavingsGoal/{accountId}: creates the cofrinho of the account or replaces it
public record SaveSavingsGoalRequest(
    // Optional: without it the cofrinho just keeps saving
    [Range(0.01, double.MaxValue, ErrorMessage = "Target amount must be greater than zero.")]
    decimal? TargetAmount = null,

    // Optional, only with a target amount: by when (any day of the month; only the month matters)
    DateOnly? TargetDate = null
);
