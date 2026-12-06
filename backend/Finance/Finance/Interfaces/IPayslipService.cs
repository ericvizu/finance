using Finance.DTOs.Payslip;

namespace Finance.Interfaces;

public interface IPayslipService
{
    Task<PayslipResponse> CreateAsync(CreatePayslipRequest request, Guid userId);
    Task<IReadOnlyList<PayslipResponse>> GetAllAsync(Guid userId, int? year, Guid? salaryId);
    Task<PayslipResponse?> GetByIdAsync(Guid id, Guid userId);
    Task<PayslipResponse> UpdateByIdAsync(Guid id, UpdatePayslipRequest request, Guid userId);
    Task<bool> DeleteByIdAsync(Guid id, Guid userId);
    Task<PayslipDraftResponse> GetDraftAsync(Guid salaryId, int year, int month, Guid userId);
}
