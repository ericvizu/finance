using Finance.Enums;

namespace Finance.Entities;

public class User
{
    public Guid Id { get; set; } // Primary Key - Uses uuidv7() for sequentiality
    public string Name { get; set; } = string.Empty; // User's full name
    public string Email { get; set; } = string.Empty; // Unique contact email
    public string PasswordHash { get; set; } = string.Empty; // Encrypted password storage
    public DateTime CreatedAt { get; set; } // Record creation timestamp
    public DateTime? UpdatedAt { get; set; } // Last modification timestamp (nullable)
    public UserRole Role { get; set; } = UserRole.User; // Role for authentication
    public ICollection<Account> Accounts { get; set; } = new List<Account>();
    public ICollection<Salary> Salaries { get; set; } = new List<Salary>();
    public ICollection<Expense> Expenses { get; set; } = new List<Expense>();
    public ICollection<Category> Categories { get; set; } = new List<Category>();
    public ICollection<Income> Incomes { get; set; } = new List<Income>();
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
    public ICollection<Payslip> Payslips { get; set; } = new List<Payslip>();
    public ICollection<RecurringIncome> RecurringIncomes { get; set; } = new List<RecurringIncome>();
    public ICollection<RecurringExpense> RecurringExpenses { get; set; } = new List<RecurringExpense>();
    public ICollection<RecurringTransfer> RecurringTransfers { get; set; } = new List<RecurringTransfer>();
    public ICollection<Transfer> Transfers { get; set; } = new List<Transfer>();
}