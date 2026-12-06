namespace Finance.Entities;

// Monthly payslip of a salary: the gross plus its lines (earnings, deductions, advances).
// The computed net becomes the income of the month, generated and kept in sync by the payslip
public class Payslip
{
    public Guid Id { get; set; } // PK

    public Guid UserId { get; set; } // FK from User
    public User User { get; set; } = null!;

    public Guid SalaryId { get; set; } // FK from Salary (the contract the payslip belongs to)
    public Salary Salary { get; set; } = null!;

    // Reference month (the month worked), not the payment date
    public int Year { get; set; }
    public int Month { get; set; }

    public DateOnly PayDate { get; set; }

    public Guid AccountId { get; set; } // FK from Account: where the net is received
    public Account Account { get; set; } = null!;

    public Guid? CategoryId { get; set; } // Optional FK from Category (type Income), copied to the income
    public Category? Category { get; set; }

    public decimal GrossAmount { get; set; }
    public decimal NetAmount { get; set; } // gross + earnings + advances - deductions - repayments

    public Guid IncomeId { get; set; } // FK from Income: the income generated with the net
    public Income Income { get; set; } = null!;

    public ICollection<PayslipItem> Items { get; set; } = new List<PayslipItem>();

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
