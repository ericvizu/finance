using Finance.Entities;
using Finance.Enums;
using Microsoft.EntityFrameworkCore;

namespace Finance.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }
    
    // Represents the physical 'Users' table in the database
    public DbSet<User> Users { get; set; }
    public DbSet<Account> Accounts { get; set; }
    public DbSet<Salary> Salaries { get; set; }
    public DbSet<Expense> Expenses { get; set; }
    public DbSet<ExpenseItem> ExpenseItems { get; set; }
    public DbSet<Category> Categories { get; set; }
    public DbSet<CategoryAlias> CategoryAliases { get; set; }
    public DbSet<Tag> Tags { get; set; }
    public DbSet<TagAlias> TagAliases { get; set; }
    public DbSet<Shortcut> Shortcuts { get; set; }
    public DbSet<TelegramLink> TelegramLinks { get; set; }
    public DbSet<Income> Incomes { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }
    public DbSet<Payslip> Payslips { get; set; }
    public DbSet<PayslipItem> PayslipItems { get; set; }
    public DbSet<RecurringIncome> RecurringIncomes { get; set; }
    public DbSet<Transfer> Transfers { get; set; }
    public DbSet<CreditCard> CreditCards { get; set; }
    public DbSet<SavingsGoal> SavingsGoals { get; set; }
    public DbSet<Invoice> Invoices { get; set; }
    public DbSet<Installment> Installments { get; set; }
    public DbSet<RecurringExpense> RecurringExpenses { get; set; }
    public DbSet<RecurringTransfer> RecurringTransfers { get; set; }

    // Configuration for the database schema using Fluent API.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // unaccent(): the transactions search ignores accents ("pao" finds "Pão de queijo")
        modelBuilder.HasPostgresExtension("unaccent");

        modelBuilder.Entity<User>(entity =>
        {
            // PK using UUID v7
            entity.HasKey(u => u.Id);
            entity.Property(u => u.Id)
                .HasDefaultValueSql("uuidv7()");

            // Name configurations
            entity.Property(u => u.Name)
                .IsRequired()
                .HasMaxLength(100);

            // Email configurations
            entity.Property(u => u.Email)
                .IsRequired()
                .HasMaxLength(150);
            
            entity.HasIndex(u => u.Email)
                .IsUnique(); // Email must be unique

            // Password configurations
            entity.Property(u => u.PasswordHash)
                .IsRequired();

            // CreatedAt configurations, auto set to now
            entity.Property(u => u.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");
            
            // No OnModelCreating do AppDbContext.cs
            entity.Property(u => u.Role)
                .IsRequired()
                .HasMaxLength(50)
                .HasConversion<string>() 
                .HasDefaultValue(UserRole.User);
        });
        modelBuilder.Entity<Account>(entity =>
        {
            // PK using UUID v7
            entity.HasKey(a => a.Id);
            entity.Property(a => a.Id)
                .HasDefaultValueSql("uuidv7()");

            // Name configurations
            entity.Property(a => a.Name)
                .IsRequired()
                .HasMaxLength(100);

            // Type stored as text ("Bank", "CreditCard"...), like CategoryType
            entity.Property(a => a.Type)
                .IsRequired()
                .HasMaxLength(20)
                .HasConversion<string>();

            // Monetary value (Precision is mandatory for PostgreSQL to avoid truncation)
            entity.Property(a => a.InitialBalance)
                .HasPrecision(18, 2)
                .IsRequired();

            // Pix key (CPF, phone, e-mail or random key: up to 77 characters; some room left)
            entity.Property(a => a.PixKey)
                .HasMaxLength(140);

            // A user can't have two accounts with the same name
            entity.HasIndex(a => new { a.UserId, a.Name })
                .IsUnique();

            // CreatedAt configurations, auto set to now
            entity.Property(a => a.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");
            
            entity.HasOne(a => a.User)
                .WithMany(u => u.Accounts)
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<Salary>(entity =>
        {
            // PK using UUID v7
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Id)
                .HasDefaultValueSql("uuidv7()");

            // Name configurations
            entity.Property(s => s.Name)
                .IsRequired()
                .HasMaxLength(100);

            // Monetary values (Precision is mandatory for PostgreSQL to avoid truncation)
            entity.Property(s => s.GrossAmount)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(s => s.NetAmount)
                .HasPrecision(18, 2)
                .IsRequired();

            // CreatedAt configurations, auto set to now
            entity.Property(s => s.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            // Relationship
            entity.HasOne(s => s.User)
                .WithMany(u => u.Salaries) 
                .HasForeignKey(s => s.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<Expense>(entity =>
        {
            // PK using UUID v7
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id)
                .HasDefaultValueSql("uuidv7()");

            // Description configurations
            entity.Property(e => e.Description)
                .IsRequired()
                .HasMaxLength(255);

            // Monetary value (Precision is mandatory for PostgreSQL to avoid decimal truncation)
            entity.Property(e => e.Amount)
                .HasPrecision(18, 2)
                .IsRequired();

            // Date spent configuration (Only date, without time)
            entity.Property(e => e.Date)
                .IsRequired();

            // CreatedAt configurations, auto set to now
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            // Relationships
            // Deleting a user removes their expenses
            entity.HasOne(e => e.User)
                .WithMany(u => u.Expenses)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // An account with expenses can't be deleted (the history would be lost).
            // NO ACTION instead of RESTRICT: PostgreSQL checks it only at the end of the statement,
            // so deleting a user still works (accounts and expenses are both removed by the cascades)
            entity.HasOne(e => e.Account)
                .WithMany()
                .HasForeignKey(e => e.AccountId)
                .OnDelete(DeleteBehavior.NoAction);

            // Optional category; deleting it keeps the expenses, just without category
            entity.HasOne(e => e.Category)
                .WithMany()
                .HasForeignKey(e => e.CategoryId)
                .OnDelete(DeleteBehavior.SetNull);

            // Optional tag; deleting it keeps the expenses, just without tag
            entity.HasOne(e => e.Tag)
                .WithMany()
                .HasForeignKey(e => e.TagId)
                .OnDelete(DeleteBehavior.SetNull);

            // An installment belongs to its purchase: deleting the purchase removes the installments
            entity.HasOne(e => e.Installment)
                .WithMany(i => i.Expenses)
                .HasForeignKey(e => e.InstallmentId)
                .OnDelete(DeleteBehavior.Cascade);

            // Expense generated by a recurring expense; deleting the recurring expense keeps what it generated
            entity.HasOne(e => e.RecurringExpense)
                .WithMany()
                .HasForeignKey(e => e.RecurringExpenseId)
                .OnDelete(DeleteBehavior.SetNull);

            // A recurring expense generates one expense per date: a second generation running at the same time fails here
            entity.HasIndex(e => new { e.RecurringExpenseId, e.Date })
                .IsUnique()
                .HasFilter("\"RecurringExpenseId\" IS NOT NULL");

            // The purchase and the number of the installment come together (or neither)
            entity.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_Expenses_Installment", "(\"InstallmentId\" IS NULL) = (\"InstallmentNumber\" IS NULL)");
                t.HasCheckConstraint("CK_Expenses_Quantity", "\"Quantity\" BETWEEN 1 AND 999");
            });
        });
        modelBuilder.Entity<ExpenseItem>(entity =>
        {
            // PK using UUID v7
            entity.HasKey(i => i.Id);
            entity.Property(i => i.Id)
                .HasDefaultValueSql("uuidv7()");

            entity.Property(i => i.Amount)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(i => i.Description)
                .HasMaxLength(255);

            entity.ToTable(t => t.HasCheckConstraint("CK_ExpenseItems_Quantity", "\"Quantity\" BETWEEN 1 AND 999"));

            // The items belong to the expense: deleting it (or taking an item out of the list) removes them
            entity.HasOne(i => i.Expense)
                .WithMany(e => e.Items)
                .HasForeignKey(i => i.ExpenseId)
                .OnDelete(DeleteBehavior.Cascade);

            // Deleting a category keeps the item and its amount, just without category (as on expenses)
            entity.HasOne(i => i.Category)
                .WithMany()
                .HasForeignKey(i => i.CategoryId)
                .OnDelete(DeleteBehavior.SetNull);

            // Deleting the tag keeps the item, without it
            entity.HasOne(i => i.Tag)
                .WithMany()
                .HasForeignKey(i => i.TagId)
                .OnDelete(DeleteBehavior.SetNull);
        });
        modelBuilder.Entity<Category>(entity =>
        {
            // PK using UUID v7
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Id)
                .HasDefaultValueSql("uuidv7()");

            // Name configurations
            entity.Property(c => c.Name)
                .IsRequired()
                .HasMaxLength(100);

            // Type stored as text ("Expense" / "Income"), like UserRole
            entity.Property(c => c.Type)
                .IsRequired()
                .HasMaxLength(20)
                .HasConversion<string>();

            // A user can't have two categories with the same name and type
            entity.HasIndex(c => new { c.UserId, c.Name, c.Type })
                .IsUnique();

            // CreatedAt configurations, auto set to now
            entity.Property(c => c.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            // "#rrggbb"
            entity.Property(c => c.Color)
                .HasMaxLength(7);

            // Group (parent category). NO ACTION: a group with subcategories can't be deleted on its own,
            // but deleting the user still removes everything (PostgreSQL checks it at the end of the statement)
            entity.HasOne(c => c.Parent)
                .WithMany(c => c.Children)
                .HasForeignKey(c => c.ParentId)
                .OnDelete(DeleteBehavior.NoAction);

            // Relationship
            entity.HasOne(c => c.User)
                .WithMany(u => u.Categories)
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<Tag>(entity =>
        {
            // PK using UUID v7
            entity.HasKey(t => t.Id);
            entity.Property(t => t.Id)
                .HasDefaultValueSql("uuidv7()");

            entity.Property(t => t.Name)
                .IsRequired()
                .HasMaxLength(50);

            entity.HasIndex(t => new { t.UserId, t.Name })
                .IsUnique();

            entity.Property(t => t.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            // Deleting the category keeps the tag, without a default
            entity.HasOne(t => t.DefaultCategory)
                .WithMany()
                .HasForeignKey(t => t.DefaultCategoryId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(t => t.User)
                .WithMany()
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<TelegramLink>(entity =>
        {
            // PK using UUID v7
            entity.HasKey(l => l.Id);
            entity.Property(l => l.Id)
                .HasDefaultValueSql("uuidv7()");

            // One chat per user, and a chat linked to one user only
            entity.HasIndex(l => l.UserId)
                .IsUnique();
            entity.HasIndex(l => l.ChatId)
                .IsUnique();
            entity.HasIndex(l => l.LinkCode)
                .IsUnique();

            entity.Property(l => l.LinkCode)
                .HasMaxLength(32);

            entity.Property(l => l.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(l => l.User)
                .WithMany()
                .HasForeignKey(l => l.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<Shortcut>(entity =>
        {
            // PK using UUID v7
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Id)
                .HasDefaultValueSql("uuidv7()");

            entity.Property(s => s.Name)
                .IsRequired()
                .HasMaxLength(50);

            entity.HasIndex(s => new { s.UserId, s.Name })
                .IsUnique();

            entity.Property(s => s.Type)
                .HasConversion<string>();

            entity.Property(s => s.Amount)
                .HasPrecision(18, 2);

            entity.Property(s => s.Description)
                .IsRequired()
                .HasMaxLength(255);

            entity.Property(s => s.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            // Deleting the account removes its shortcuts; deleting the category or tag keeps them, without it
            entity.HasOne(s => s.Account)
                .WithMany()
                .HasForeignKey(s => s.AccountId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(s => s.Category)
                .WithMany()
                .HasForeignKey(s => s.CategoryId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(s => s.Tag)
                .WithMany()
                .HasForeignKey(s => s.TagId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(s => s.User)
                .WithMany()
                .HasForeignKey(s => s.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<TagAlias>(entity =>
        {
            // PK using UUID v7
            entity.HasKey(a => a.Id);
            entity.Property(a => a.Id)
                .HasDefaultValueSql("uuidv7()");

            entity.Property(a => a.Alias)
                .IsRequired()
                .HasMaxLength(30);

            entity.HasIndex(a => new { a.UserId, a.Alias })
                .IsUnique();

            entity.Property(a => a.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            // Deleting the tag removes its aliases
            entity.HasOne(a => a.Tag)
                .WithMany(t => t.Aliases)
                .HasForeignKey(a => a.TagId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<CategoryAlias>(entity =>
        {
            // PK using UUID v7
            entity.HasKey(a => a.Id);
            entity.Property(a => a.Id)
                .HasDefaultValueSql("uuidv7()");

            entity.Property(a => a.Alias)
                .IsRequired()
                .HasMaxLength(30);

            // An alias points to a single category of the user, whatever its type
            entity.HasIndex(a => new { a.UserId, a.Alias })
                .IsUnique();

            // CreatedAt configurations, auto set to now
            entity.Property(a => a.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            // Deleting the category removes its aliases
            entity.HasOne(a => a.Category)
                .WithMany(c => c.Aliases)
                .HasForeignKey(a => a.CategoryId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<Income>(entity =>
        {
            // PK using UUID v7
            entity.HasKey(i => i.Id);
            entity.Property(i => i.Id)
                .HasDefaultValueSql("uuidv7()");

            // Description configurations
            entity.Property(i => i.Description)
                .IsRequired()
                .HasMaxLength(255);

            // Monetary value (Precision is mandatory for PostgreSQL to avoid decimal truncation)
            entity.Property(i => i.Amount)
                .HasPrecision(18, 2)
                .IsRequired();

            // Date received (Only date, without time)
            entity.Property(i => i.Date)
                .IsRequired();

            // CreatedAt configurations, auto set to now
            entity.Property(i => i.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            // Relationships (same rules as Expense)
            // Deleting a user removes their incomes
            entity.HasOne(i => i.User)
                .WithMany(u => u.Incomes)
                .HasForeignKey(i => i.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // An account with incomes can't be deleted (NO ACTION, see Expense)
            entity.HasOne(i => i.Account)
                .WithMany()
                .HasForeignKey(i => i.AccountId)
                .OnDelete(DeleteBehavior.NoAction);

            // Optional category; deleting it keeps the incomes, just without category
            entity.HasOne(i => i.Category)
                .WithMany()
                .HasForeignKey(i => i.CategoryId)
                .OnDelete(DeleteBehavior.SetNull);

            // Income generated by a recurring income; deleting the recurring income keeps what it generated
            entity.HasOne(i => i.RecurringIncome)
                .WithMany()
                .HasForeignKey(i => i.RecurringIncomeId)
                .OnDelete(DeleteBehavior.SetNull);

            // A recurring income generates one income per date: a second generation running at the same time fails here
            entity.HasIndex(i => new { i.RecurringIncomeId, i.Date })
                .IsUnique()
                .HasFilter("\"RecurringIncomeId\" IS NOT NULL");

            // A refund belongs to its expense: deleting the expense removes its refunds
            entity.HasOne(i => i.RefundOfExpense)
                .WithMany(e => e.Refunds)
                .HasForeignKey(i => i.RefundOfExpenseId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<RecurringIncome>(entity =>
        {
            // PK using UUID v7
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Id)
                .HasDefaultValueSql("uuidv7()");

            entity.Property(r => r.Description)
                .IsRequired()
                .HasMaxLength(255);

            // Monetary value (Precision is mandatory for PostgreSQL to avoid decimal truncation)
            entity.Property(r => r.Amount)
                .HasPrecision(18, 2);

            // CreatedAt configurations, auto set to now
            entity.Property(r => r.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            // Relationships
            // Deleting a user removes their recurring incomes
            entity.HasOne(r => r.User)
                .WithMany(u => u.RecurringIncomes)
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // An account used by a recurring income can't be deleted (NO ACTION, see Expense)
            entity.HasOne(r => r.Account)
                .WithMany()
                .HasForeignKey(r => r.AccountId)
                .OnDelete(DeleteBehavior.NoAction);

            // Optional category; deleting it keeps the recurring income, just without category
            entity.HasOne(r => r.Category)
                .WithMany()
                .HasForeignKey(r => r.CategoryId)
                .OnDelete(DeleteBehavior.SetNull);

            // The salary's schedule goes with it (a salary can only be deleted while it has no payslips)
            entity.HasOne(r => r.Salary)
                .WithMany()
                .HasForeignKey(r => r.SalaryId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<Payslip>(entity =>
        {
            // PK using UUID v7
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Id)
                .HasDefaultValueSql("uuidv7()");

            // Monetary values (Precision is mandatory for PostgreSQL to avoid truncation)
            entity.Property(p => p.GrossAmount)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(p => p.NetAmount)
                .HasPrecision(18, 2)
                .IsRequired();

            // One payslip per salary and month
            entity.HasIndex(p => new { p.SalaryId, p.Year, p.Month })
                .IsUnique();

            // CreatedAt configurations, auto set to now
            entity.Property(p => p.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            // Relationships
            // Deleting a user removes their payslips
            entity.HasOne(p => p.User)
                .WithMany(u => u.Payslips)
                .HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // A salary with payslips can't be deleted (NO ACTION, see Expense: deleting the user still works)
            entity.HasOne(p => p.Salary)
                .WithMany(s => s.Payslips)
                .HasForeignKey(p => p.SalaryId)
                .OnDelete(DeleteBehavior.NoAction);

            // Same rule as incomes: an account used by payslips can't be deleted
            entity.HasOne(p => p.Account)
                .WithMany()
                .HasForeignKey(p => p.AccountId)
                .OnDelete(DeleteBehavior.NoAction);

            // Optional category; deleting it keeps the payslip, just without category
            entity.HasOne(p => p.Category)
                .WithMany()
                .HasForeignKey(p => p.CategoryId)
                .OnDelete(DeleteBehavior.SetNull);

            // The generated income belongs to a single payslip and is only changed through it
            entity.HasIndex(p => p.IncomeId)
                .IsUnique();

            entity.HasOne(p => p.Income)
                .WithOne()
                .HasForeignKey<Payslip>(p => p.IncomeId)
                .OnDelete(DeleteBehavior.NoAction);
        });
        modelBuilder.Entity<PayslipItem>(entity =>
        {
            // PK using UUID v7
            entity.HasKey(i => i.Id);
            entity.Property(i => i.Id)
                .HasDefaultValueSql("uuidv7()");

            // Type stored as text ("Earning", "Deduction"...), like CategoryType
            entity.Property(i => i.Type)
                .IsRequired()
                .HasMaxLength(20)
                .HasConversion<string>();

            entity.Property(i => i.Description)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(i => i.Amount)
                .HasPrecision(18, 2)
                .IsRequired();

            // The lines belong to the payslip: deleting it (or taking a line out of the list) removes them
            entity.HasOne(i => i.Payslip)
                .WithMany(p => p.Items)
                .HasForeignKey(i => i.PayslipId)
                .OnDelete(DeleteBehavior.Cascade);

            // An advance that was already (partly) paid back can't be deleted (NO ACTION, see Expense)
            entity.HasOne(i => i.Advance)
                .WithMany(i => i.Repayments)
                .HasForeignKey(i => i.AdvanceId)
                .OnDelete(DeleteBehavior.NoAction);
        });
        modelBuilder.Entity<RefreshToken>(entity =>
        {
            // PK using UUID v7
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Id)
                .HasDefaultValueSql("uuidv7()");

            // SHA-256 in hex = 64 characters; unique so the lookup by hash is fast and unambiguous
            entity.Property(r => r.TokenHash)
                .IsRequired()
                .HasMaxLength(64);

            entity.HasIndex(r => r.TokenHash)
                .IsUnique();

            entity.Property(r => r.ExpiresAt)
                .IsRequired();

            // CreatedAt configurations, auto set to now
            entity.Property(r => r.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            // Deleting a user removes their sessions
            entity.HasOne(r => r.User)
                .WithMany(u => u.RefreshTokens)
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<Transfer>(entity =>
        {
            // PK using UUID v7
            entity.HasKey(t => t.Id);
            entity.Property(t => t.Id)
                .HasDefaultValueSql("uuidv7()");

            // Description configurations (may be empty, like expenses and incomes)
            entity.Property(t => t.Description)
                .IsRequired()
                .HasMaxLength(255);

            // Monetary value (Precision is mandatory for PostgreSQL to avoid decimal truncation)
            entity.Property(t => t.Amount)
                .HasPrecision(18, 2)
                .IsRequired();

            // Date of the transfer (Only date, without time)
            entity.Property(t => t.Date)
                .IsRequired();

            // CreatedAt configurations, auto set to now
            entity.Property(t => t.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            // Moving money to the same account means nothing
            entity.ToTable(t => t.HasCheckConstraint(
                "CK_Transfers_DifferentAccounts", "\"FromAccountId\" <> \"ToAccountId\""));

            // Deleting a user removes their transfers
            entity.HasOne(t => t.User)
                .WithMany(u => u.Transfers)
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // An account with transfers (on either side) can't be deleted (NO ACTION, see Expense)
            entity.HasOne(t => t.FromAccount)
                .WithMany()
                .HasForeignKey(t => t.FromAccountId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(t => t.ToAccount)
                .WithMany()
                .HasForeignKey(t => t.ToAccountId)
                .OnDelete(DeleteBehavior.NoAction);

            // Payment of an invoice; the transfer stays if the invoice goes away (with its card)
            // Transfer generated by a recurring transfer; deleting the recurring transfer keeps what it generated
            entity.HasOne(t => t.RecurringTransfer)
                .WithMany()
                .HasForeignKey(t => t.RecurringTransferId)
                .OnDelete(DeleteBehavior.SetNull);

            // A recurring transfer generates one transfer per date: a second generation running at the same time fails here
            entity.HasIndex(t => new { t.RecurringTransferId, t.Date })
                .IsUnique()
                .HasFilter("\"RecurringTransferId\" IS NOT NULL");

            entity.HasOne(t => t.Invoice)
                .WithMany()
                .HasForeignKey(t => t.InvoiceId)
                .OnDelete(DeleteBehavior.SetNull);
        });
        modelBuilder.Entity<CreditCard>(entity =>
        {
            // One per account: the account id is also the key
            entity.HasKey(c => c.AccountId);

            // Monetary value (Precision is mandatory for PostgreSQL to avoid decimal truncation)
            entity.Property(c => c.CreditLimit)
                .HasPrecision(18, 2)
                .IsRequired();

            // CreatedAt configurations, auto set to now
            entity.Property(c => c.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_CreditCards_DueDay", "\"DueDay\" BETWEEN 1 AND 31");
                t.HasCheckConstraint("CK_CreditCards_ClosingDaysBeforeDue", "\"ClosingDaysBeforeDue\" BETWEEN 1 AND 28");
            });

            // The settings go away with the account
            entity.HasOne(c => c.Account)
                .WithOne(a => a.CreditCard)
                .HasForeignKey<CreditCard>(c => c.AccountId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<SavingsGoal>(entity =>
        {
            // One per account: the account id is also the key
            entity.HasKey(g => g.AccountId);

            // Monetary value (Precision is mandatory for PostgreSQL to avoid decimal truncation); null = just saving
            entity.Property(g => g.TargetAmount)
                .HasPrecision(18, 2);

            // CreatedAt configurations, auto set to now
            entity.Property(g => g.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            // A null target passes the first check (NULL > 0 isn't false); a date needs a target
            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_SavingsGoals_TargetAmount", "\"TargetAmount\" > 0");
                t.HasCheckConstraint("CK_SavingsGoals_TargetDate", "\"TargetDate\" IS NULL OR \"TargetAmount\" IS NOT NULL");
            });

            // The goal goes away with the account (the money is the account's)
            entity.HasOne(g => g.Account)
                .WithOne(a => a.SavingsGoal)
                .HasForeignKey<SavingsGoal>(g => g.AccountId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<Invoice>(entity =>
        {
            // PK using UUID v7
            entity.HasKey(i => i.Id);
            entity.Property(i => i.Id)
                .HasDefaultValueSql("uuidv7()");

            entity.Property(i => i.ClosingDate)
                .IsRequired();
            entity.Property(i => i.DueDate)
                .IsRequired();

            // CreatedAt configurations, auto set to now
            entity.Property(i => i.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.ToTable(t => t.HasCheckConstraint(
                "CK_Invoices_DueAfterClosing", "\"DueDate\" > \"ClosingDate\""));

            // One invoice per due date of a card: a second generation running at the same time fails here
            entity.HasIndex(i => new { i.AccountId, i.DueDate })
                .IsUnique();

            // The invoices go away with the card account
            entity.HasOne(i => i.Account)
                .WithMany()
                .HasForeignKey(i => i.AccountId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<Installment>(entity =>
        {
            // PK using UUID v7
            entity.HasKey(i => i.Id);
            entity.Property(i => i.Id)
                .HasDefaultValueSql("uuidv7()");

            entity.Property(i => i.Description)
                .IsRequired()
                .HasMaxLength(255);

            // Monetary value (Precision is mandatory for PostgreSQL to avoid decimal truncation)
            entity.Property(i => i.TotalAmount)
                .HasPrecision(18, 2)
                .IsRequired();

            // CreatedAt configurations, auto set to now
            entity.Property(i => i.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            // Two installments at least (one is a regular expense); more than 72 is surely a mistake
            entity.ToTable(t => t.HasCheckConstraint(
                "CK_Installments_Count", "\"Count\" BETWEEN 2 AND 72"));

            // Deleting a user removes their purchases (the installments go with them)
            entity.HasOne(i => i.User)
                .WithMany()
                .HasForeignKey(i => i.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // An account with purchases in installments can't be deleted (NO ACTION, see Expense)
            entity.HasOne(i => i.Account)
                .WithMany()
                .HasForeignKey(i => i.AccountId)
                .OnDelete(DeleteBehavior.NoAction);

            // Optional category; deleting it keeps the purchase, just without category
            entity.HasOne(i => i.Category)
                .WithMany()
                .HasForeignKey(i => i.CategoryId)
                .OnDelete(DeleteBehavior.SetNull);
        });
        modelBuilder.Entity<RecurringExpense>(entity =>
        {
            // PK using UUID v7
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Id)
                .HasDefaultValueSql("uuidv7()");

            entity.Property(r => r.Description)
                .IsRequired()
                .HasMaxLength(255);

            // Monetary value (Precision is mandatory for PostgreSQL to avoid decimal truncation)
            entity.Property(r => r.Amount)
                .HasPrecision(18, 2)
                .IsRequired();

            // CreatedAt configurations, auto set to now
            entity.Property(r => r.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_RecurringExpenses_DayOfMonth", "\"DayOfMonth\" BETWEEN 1 AND 31");
                t.HasCheckConstraint("CK_RecurringExpenses_Amount", "\"Amount\" > 0");
            });

            // Relationships
            // Deleting a user removes their recurring expenses
            entity.HasOne(r => r.User)
                .WithMany(u => u.RecurringExpenses)
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // An account used by a recurring expense can't be deleted (NO ACTION, see Expense)
            entity.HasOne(r => r.Account)
                .WithMany()
                .HasForeignKey(r => r.AccountId)
                .OnDelete(DeleteBehavior.NoAction);

            // Optional category; deleting it keeps the recurring expense, just without category
            entity.HasOne(r => r.Category)
                .WithMany()
                .HasForeignKey(r => r.CategoryId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<RecurringTransfer>(entity =>
        {
            // PK using UUID v7
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Id)
                .HasDefaultValueSql("uuidv7()");

            entity.Property(r => r.Description)
                .IsRequired()
                .HasMaxLength(255);

            // Monetary value (Precision is mandatory for PostgreSQL to avoid decimal truncation)
            entity.Property(r => r.Amount)
                .HasPrecision(18, 2);

            // CreatedAt configurations, auto set to now
            entity.Property(r => r.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_RecurringTransfers_DayOfMonth", "\"DayOfMonth\" BETWEEN 1 AND 31");
                t.HasCheckConstraint("CK_RecurringTransfers_Amount", "\"Amount\" IS NULL OR \"Amount\" > 0");
                // A fixed amount or the amount of a recurring income, never both or neither
                t.HasCheckConstraint(
                    "CK_RecurringTransfers_AmountSource", "(\"Amount\" IS NULL) <> (\"RecurringIncomeId\" IS NULL)");
                t.HasCheckConstraint("CK_RecurringTransfers_Accounts", "\"FromAccountId\" <> \"ToAccountId\"");
            });

            // Relationships
            // Deleting a user removes their recurring transfers
            entity.HasOne(r => r.User)
                .WithMany(u => u.RecurringTransfers)
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // An account used by a recurring transfer can't be deleted (NO ACTION, see Transfer)
            entity.HasOne(r => r.FromAccount)
                .WithMany()
                .HasForeignKey(r => r.FromAccountId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(r => r.ToAccount)
                .WithMany()
                .HasForeignKey(r => r.ToAccountId)
                .OnDelete(DeleteBehavior.NoAction);

            // A recurring income whose amount a recurring transfer takes can't be deleted (the service says so first)
            entity.HasOne(r => r.RecurringIncome)
                .WithMany()
                .HasForeignKey(r => r.RecurringIncomeId)
                .OnDelete(DeleteBehavior.NoAction);
        });
    }
}