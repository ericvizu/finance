using Finance.Shared;

namespace Finance.Features.Transfers;

public interface ITransferService
{
    // invoiceId: the invoice this transfer pays (only the invoice payment informs it)
    Task<TransferResponse> CreateAsync(CreateTransferRequest request, Guid userId, Guid? invoiceId = null);
    Task<PagedResponse<TransferResponse>> GetAllByUserIdAsync(Guid userId, TransferFilter filter, PaginationQuery pagination);
    Task<TransferResponse?> GetByIdAsync(Guid id, Guid userId);
    Task<TransferResponse> UpdateByIdAsync(Guid id, UpdateTransferRequest request, Guid userId);
    Task<bool> DeleteByIdAsync(Guid id, Guid userId);
}
