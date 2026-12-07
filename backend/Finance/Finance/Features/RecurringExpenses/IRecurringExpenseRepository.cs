using Finance.Entities;
using Microsoft.EntityFrameworkCore.Storage;

namespace Finance.Features.RecurringExpenses;

public interface IRecurringExpenseRepository
{
    Task<RecurringExpense?> GetByIdAsync(Guid id, Guid userId);
    Task<IReadOnlyList<RecurringExpense>> GetAllByUserIdAsync(Guid userId);
    // Recurring expenses with months still to generate up to the given month (first day)
    Task<IReadOnlyList<RecurringExpense>> GetPendingAsync(Guid userId, DateOnly month);
    void Add(RecurringExpense recurringExpense);
    void Remove(RecurringExpense recurringExpense);
    // Transaction holding a per-user lock, so two generations at the same time don't create the same month twice
    Task<IDbContextTransaction> BeginGenerationAsync(Guid userId);
    Task<bool> SaveChangesAsync();
}
