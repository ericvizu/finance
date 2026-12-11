namespace Finance.Entities;

// Transfer between two of the user's accounts that repeats every month (e.g. the salary sent by Pix from the bank
// it falls in to the account it's spent from). Each month it becomes a regular transfer on the chosen day, which the
// user can adjust like any other
public class RecurringTransfer
{
    public Guid Id { get; set; } // PK

    public Guid UserId { get; set; } // FK from User
    public User User { get; set; } = null!;

    public string Description { get; set; } = string.Empty;

    // Fixed amount of each month's transfer; null when it takes the amount of a recurring income (RecurringIncomeId)
    public decimal? Amount { get; set; }

    // Optional FK from RecurringIncome: each month the transfer takes the amount of the income this recurring income
    // generated that month (e.g. the salary's net, which changes with the payslip). Exactly one of Amount and this
    public Guid? RecurringIncomeId { get; set; }
    public RecurringIncome? RecurringIncome { get; set; }

    // Day of the month the transfer falls on (1 to 31; in shorter months, the last day)
    public int DayOfMonth { get; set; }

    public Guid FromAccountId { get; set; } // FK from Account: where the money leaves
    public Account FromAccount { get; set; } = null!;

    public Guid ToAccountId { get; set; } // FK from Account: where the money arrives
    public Account ToAccount { get; set; } = null!;

    // First and last month (only year and month matter; stored as the first day)
    public DateOnly StartMonth { get; set; }
    public DateOnly? EndMonth { get; set; }

    // Last month already generated (first day); the generation never repeats a month,
    // so a generated transfer the user deleted doesn't come back
    public DateOnly? LastGeneratedMonth { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
