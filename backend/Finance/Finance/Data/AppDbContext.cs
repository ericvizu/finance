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
    public DbSet<Income> Incomes { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }

    // Configuration for the database schema using Fluent API.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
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
    }
}