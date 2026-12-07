using Finance.Entities;

namespace Finance.Features.Transfers;

public interface ITransferRepository
{
    Task<Transfer?> GetByIdAsync(Guid id, Guid userId);
    Task<(IReadOnlyList<Transfer> Items, int TotalCount)> GetPagedByUserIdAsync(
        Guid userId, TransferFilter filter, int page, int pageSize);
    void Add(Transfer transfer);
    void Remove(Transfer transfer);

    Task<bool> SaveChangesAsync();
}
