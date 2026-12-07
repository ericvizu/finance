using Finance.Entities;

namespace Finance.Interfaces;

public interface IRecurringIncomeRepository
{
    // With the salary (for its name and net)
    Task<RecurringIncome?> GetByIdAsync(Guid id, Guid userId);
    Task<IReadOnlyList<RecurringIncome>> GetAllByUserIdAsync(Guid userId);
    // Recurring incomes with months still to generate up to `month` (first day), with the salary; tracked
    Task<IReadOnlyList<RecurringIncome>> GetPendingAsync(Guid userId, DateOnly month);
    Task<bool> ExistsForSalaryAsync(Guid salaryId, Guid? exceptId = null);

    void Add(RecurringIncome recurringIncome);
    void Remove(RecurringIncome recurringIncome);

    Task<bool> SaveChangesAsync();
}
