namespace Finance.Features.Installments;

public interface IInstallmentService
{
    Task<InstallmentResponse> CreateAsync(SaveInstallmentRequest request, Guid userId);
    Task<IReadOnlyList<InstallmentResponse>> GetAllAsync(Guid userId);
    Task<InstallmentResponse?> GetByIdAsync(Guid id, Guid userId);
    Task<InstallmentResponse> UpdateAsync(Guid id, SaveInstallmentRequest request, Guid userId);
    Task<bool> DeleteAsync(Guid id, Guid userId);
}
