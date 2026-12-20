namespace Finance.Entities;

// Goal of a savings account (cofrinho: Porta, Presentes), keyed by the account like the credit card settings.
// The money is the account balance, fed by transfers; the goal only says how much and, optionally, by when.
// Without a target amount the cofrinho just keeps saving (no progress, no date)
public class SavingsGoal
{
    public Guid AccountId { get; set; } // PK and FK from Account
    public Account Account { get; set; } = null!;

    public decimal? TargetAmount { get; set; } // null: just saving, no goal
    public DateOnly? TargetDate { get; set; } // optional, only with a target amount: gives how much to save per month

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
