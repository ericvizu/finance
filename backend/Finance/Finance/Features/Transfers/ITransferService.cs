using Finance.Shared;

namespace Finance.Features.Transfers;

public interface ITransferService
{
    Task<TransferResponse> CreateAsync(CreateTransferRequest request, Guid userId);
    Task<PagedResponse<TransferResponse>> GetAllByUserIdAsync(Guid userId, TransferFilter filter, PaginationQuery pagination);
    Task<TransferResponse?> GetByIdAsync(Guid id, Guid userId);
    Task<TransferResponse> UpdateByIdAsync(Guid id, UpdateTransferRequest request, Guid userId);
    Task<bool> DeleteByIdAsync(Guid id, Guid userId);
}
