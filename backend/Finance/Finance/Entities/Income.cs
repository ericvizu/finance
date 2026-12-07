namespace Finance.Entities;

public class Income
{
    public Guid Id { get; set; } // PK

    public Guid UserId { get; set; } // FK from User
    public User User { get; set; } = null!;

    public Guid AccountId { get; set; } // FK from Account
    public Account Account { get; set; } = null!;

    public Guid? CategoryId { get; set; } // Optional FK from Category
    public Category? Category { get; set; }

    public decimal Amount { get; set; }
    public DateOnly Date { get; set; }
    public string Description { get; set; } = string.Empty;

    public Guid? RecurringIncomeId { get; set; } // Optional FK from RecurringIncome: the template that generated it
    public RecurringIncome? RecurringIncome { get; set; }

    // Only a refund (estorno / reembolso): the expense it gives money back for. A refund is not income: it
    // deducts from that expense in the summaries (its category and group), and goes with the expense
    public Guid? RefundOfExpenseId { get; set; }
    public Expense? RefundOfExpense { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
