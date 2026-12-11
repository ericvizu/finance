using Finance.Entities;
using Microsoft.EntityFrameworkCore.Storage;

namespace Finance.Features.RecurringIncomes;

public interface IRecurringIncomeRepository
{
    // With the salary (for its name and net)
    Task<RecurringIncome?> GetByIdAsync(Guid id, Guid userId);
    Task<IReadOnlyList<RecurringIncome>> GetAllByUserIdAsync(Guid userId);
    // Recurring incomes with months still to generate up to `month` (first day), with the salary; tracked
    Task<IReadOnlyList<RecurringIncome>> GetPendingAsync(Guid userId, DateOnly month);
    Task<bool> ExistsForSalaryAsync(Guid salaryId, Guid? exceptId = null);
    // The recurring income of a salary, tracked (null when it has none)
    Task<RecurringIncome?> GetBySalaryIdAsync(Guid salaryId);

    // Starts the transaction of a generation, holding a per-user lock until it ends: a second generation
    // (another tab) waits and then finds the months already generated
    Task<IDbContextTransaction> BeginGenerationAsync(Guid userId);

    // A recurring transfer takes its amount (it can't be deleted while so)
    Task<bool> IsUsedByRecurringTransferAsync(Guid id);

    void Add(RecurringIncome recurringIncome);
    void Remove(RecurringIncome recurringIncome);

    Task<bool> SaveChangesAsync();
}
