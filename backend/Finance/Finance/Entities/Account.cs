using Finance.Enums;

namespace Finance.Entities;

public class Account
{
    public Guid Id { get; set; } // PK
    public Guid UserId { get; set; } // FK from User
    public User User { get; set; } = null!;
    public string Name { get; set; } = string.Empty;
    public AccountType Type { get; set; } = AccountType.Bank;
    public decimal InitialBalance { get; set; } // Balance when the account was added to the app
    public string? PixKey { get; set; } // where to send the pix; used in person accounts (settlements)
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public CreditCard? CreditCard { get; set; } // only for accounts of type CreditCard
    public SavingsGoal? SavingsGoal { get; set; } // only for accounts of type Bank or Cash (cofrinhos)
}