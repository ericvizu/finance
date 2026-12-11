namespace Finance.Features.RecurringTransfers;

public interface IRecurringTransferService
{
    Task<RecurringTransferResponse> CreateAsync(SaveRecurringTransferRequest request, Guid userId);
    Task<IReadOnlyList<RecurringTransferResponse>> GetAllAsync(Guid userId);
    Task<RecurringTransferResponse?> GetByIdAsync(Guid id, Guid userId);
    Task<RecurringTransferResponse> UpdateByIdAsync(Guid id, SaveRecurringTransferRequest request, Guid userId);
    Task<bool> DeleteByIdAsync(Guid id, Guid userId);
}
