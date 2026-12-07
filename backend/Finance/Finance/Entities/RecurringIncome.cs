namespace Finance.Entities;

// Fixed income that repeats every month (e.g. a rent received, or the salary). Each month it becomes an income
// on the chosen day; when linked to a salary it becomes that month's payslip instead (the net is the income)
public class RecurringIncome
{
    public Guid Id { get; set; } // PK

    public Guid UserId { get; set; } // FK from User
    public User User { get; set; } = null!;

    public string Description { get; set; } = string.Empty;

    // Amount of each income; null when linked to a salary (the payslip computes the net)
    public decimal? Amount { get; set; }

    // Day of the month the income falls on (1 to 31; in shorter months, the last day)
    public int DayOfMonth { get; set; }

    public Guid AccountId { get; set; } // FK from Account: where the income is received
    public Account Account { get; set; } = null!;

    public Guid? CategoryId { get; set; } // Optional FK from Category (type Income)
    public Category? Category { get; set; }

    public Guid? SalaryId { get; set; } // Optional FK from Salary: generates the payslip of each month
    public Salary? Salary { get; set; }

    // First and last month (only year and month matter; stored as the first day)
    public DateOnly StartMonth { get; set; }
    public DateOnly? EndMonth { get; set; }

    // Last month already generated (first day); the generation never repeats a month,
    // so a generated income the user deleted doesn't come back
    public DateOnly? LastGeneratedMonth { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
