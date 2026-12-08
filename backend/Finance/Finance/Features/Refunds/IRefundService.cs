namespace Finance.Features.Refunds;

public interface IRefundService
{
    Task<RefundResponse> CreateAsync(CreateRefundRequest request, Guid userId);
    Task<RefundResponse?> GetByIdAsync(Guid id, Guid userId);
    // The refunds of one expense, oldest first; null when the expense doesn't exist
    Task<IReadOnlyList<RefundResponse>?> GetByExpenseAsync(Guid expenseId, Guid userId);
    Task<RefundResponse> UpdateAsync(Guid id, UpdateRefundRequest request, Guid userId);
    Task<bool> DeleteAsync(Guid id, Guid userId);
}
