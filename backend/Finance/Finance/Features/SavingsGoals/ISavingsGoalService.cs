namespace Finance.Features.SavingsGoals;

public interface ISavingsGoalService
{
    Task<IReadOnlyList<SavingsGoalResponse>> GetAllAsync(Guid userId);
    Task<SavingsGoalResponse?> GetByAccountIdAsync(Guid accountId, Guid userId);
    Task<SavingsGoalResponse> SaveAsync(Guid accountId, SaveSavingsGoalRequest request, Guid userId);
    Task<bool> DeleteAsync(Guid accountId, Guid userId);
    Task<SavingsGoalResponse> MoveAsync(Guid accountId, SavingsMovementRequest request, Guid userId);
}
