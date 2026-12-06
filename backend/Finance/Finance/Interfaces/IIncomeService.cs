using Finance.DTOs.Income;

namespace Finance.Interfaces;

public interface IIncomeService
{
    Task<IncomeResponse> CreateAsync(CreateIncomeRequest request, Guid userId);
    Task<IEnumerable<IncomeResponse>> GetAllByUserIdAsync(Guid userId);
    Task<IncomeResponse?> GetByIdAsync(Guid id, Guid userId);
    Task<IEnumerable<IncomeResponse>> GetAllByAccountAsync(Guid accountId, Guid userId);
    Task<IncomeResponse> UpdateByIdAsync(Guid id, UpdateIncomeRequest request, Guid userId);
    Task<bool> DeleteByIdAsync(Guid id, Guid userId);
}
