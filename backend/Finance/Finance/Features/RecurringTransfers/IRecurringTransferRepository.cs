using Finance.Entities;
using Microsoft.EntityFrameworkCore.Storage;

namespace Finance.Features.RecurringTransfers;

public interface IRecurringTransferRepository
{
    // With the recurring income (and its salary) whose amount it takes
    Task<RecurringTransfer?> GetByIdAsync(Guid id, Guid userId);
    Task<IReadOnlyList<RecurringTransfer>> GetAllByUserIdAsync(Guid userId);
    // Recurring transfers with months still to generate up to the given month (first day)
    Task<IReadOnlyList<RecurringTransfer>> GetPendingAsync(Guid userId, DateOnly month);
    // What the recurring income brought in the month (first day); null when nothing arrived yet
    Task<IncomeOfMonth?> GetIncomeOfMonthAsync(RecurringIncome recurringIncome, DateOnly month);
    void Add(RecurringTransfer recurringTransfer);
    void Remove(RecurringTransfer recurringTransfer);
    // Transaction holding a per-user lock, so two generations at the same time don't create the same month twice
    Task<IDbContextTransaction> BeginGenerationAsync(Guid userId);
    Task<bool> SaveChangesAsync();
}
