using Finance.Entities;

namespace Finance.Features.SavingsGoals;

public interface ISavingsGoalRepository
{
    // Only when the account is the user's
    Task<SavingsGoal?> GetByAccountIdAsync(Guid accountId, Guid userId);
    // The goals of the user (or only the one of accountId) with the balances, by account name
    Task<IReadOnlyList<SavingsGoalRow>> GetRowsAsync(
        Guid userId, DateOnly monthFrom, DateOnly monthTo, DateOnly asOf, Guid? accountId = null);
    void Add(SavingsGoal goal);
    void Remove(SavingsGoal goal);

    Task<bool> SaveChangesAsync();
}
