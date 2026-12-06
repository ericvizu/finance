using Finance.DTOs.Common;
using Finance.DTOs.Expense;

namespace Finance.Interfaces;

public interface IExpenseService
{
    Task<ExpenseResponse> CreateAsync(CreateExpenseRequest request, Guid userId);
    Task<PagedResponse<ExpenseResponse>> GetAllByUserIdAsync(Guid userId, TransactionFilter filter, PaginationQuery pagination);
    Task<ExpenseResponse?> GetByIdAsync(Guid id, Guid userId);
    Task<IEnumerable<ExpenseResponse>> GetAllByAccountAsync(Guid accountId, Guid userId);
    Task<ExpenseResponse> UpdateByIdAsync(Guid id, UpdateExpenseRequest request, Guid userId);
    Task<bool> DeleteByIdAsync(Guid id, Guid userId); 
}