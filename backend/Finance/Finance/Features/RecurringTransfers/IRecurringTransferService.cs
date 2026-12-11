namespace Finance.Features.RecurringTransfers;

public interface IRecurringTransferService
{
    Task<RecurringTransferResponse> CreateAsync(SaveRecurringTransferRequest request, Guid userId);
    Task<IReadOnlyList<RecurringTransferResponse>> GetAllAsync(Guid userId);
    Task<RecurringTransferResponse?> GetByIdAsync(Guid id, Guid userId);
    Task<RecurringTransferResponse> UpdateByIdAsync(Guid id, SaveRecurringTransferRequest request, Guid userId);
    Task<bool> DeleteByIdAsync(Guid id, Guid userId);
    // Generates the transfers still missing up to the current month (the recurring incomes first)
    Task<GenerateRecurringTransfersResponse> GenerateAsync(Guid userId);
}
