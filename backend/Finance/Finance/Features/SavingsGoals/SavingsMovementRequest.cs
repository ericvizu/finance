using System.ComponentModel.DataAnnotations;

namespace Finance.Features.SavingsGoals;

// POST api/SavingsGoal/{accountId}/movement: puts money in the cofrinho (Guardar) or takes it out (Tirar, Withdraw).
// Without OtherAccountId the money comes from / goes to "Fora do app" (no other account changes)
public record SavingsMovementRequest(
    [Required(ErrorMessage = "Amount is mandatory.")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than zero.")]
    decimal? Amount,

    [Required(ErrorMessage = "The date is mandatory.")]
    DateOnly? Date,

    bool Withdraw = false,

    // Where the money comes from (Guardar) or goes to (Tirar); null = outside the app
    Guid? OtherAccountId = null
);
