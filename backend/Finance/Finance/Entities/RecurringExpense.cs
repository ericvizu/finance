namespace Finance.Entities;

// Fixed expense or subscription that repeats every month (e.g. Spotify, phone, rent). Each month it becomes
// a regular expense on the chosen day, which the user can adjust like any other
public class RecurringExpense
{
    public Guid Id { get; set; } // PK

    public Guid UserId { get; set; } // FK from User
    public User User { get; set; } = null!;

    public string Description { get; set; } = string.Empty;

    // Default amount of each month's expense
    public decimal Amount { get; set; }

    // Day of the month the expense falls on (1 to 31; in shorter months, the last day)
    public int DayOfMonth { get; set; }

    public Guid AccountId { get; set; } // FK from Account: how it is paid (account or credit card account)
    public Account Account { get; set; } = null!;

    public Guid? CategoryId { get; set; } // Optional FK from Category (type Expense)
    public Category? Category { get; set; }

    // First and last month (only year and month matter; stored as the first day)
    public DateOnly StartMonth { get; set; }
    public DateOnly? EndMonth { get; set; }

    // Last month already generated (first day); the generation never repeats a month,
    // so a generated expense the user deleted doesn't come back
    public DateOnly? LastGeneratedMonth { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
