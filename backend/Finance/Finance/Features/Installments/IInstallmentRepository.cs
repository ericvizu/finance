using Finance.Entities;

namespace Finance.Features.Installments;

public interface IInstallmentRepository
{
    // With the account, the category and the installments (tracked: edits replace the installments)
    Task<Installment?> GetByIdAsync(Guid id, Guid userId);
    // Same, read-only, for the list
    Task<IReadOnlyList<Installment>> GetAllByUserIdAsync(Guid userId);
    void Add(Installment installment);
    void Remove(Installment installment);
    void RemoveExpenses(IEnumerable<Expense> expenses);

    Task<bool> SaveChangesAsync();
}
