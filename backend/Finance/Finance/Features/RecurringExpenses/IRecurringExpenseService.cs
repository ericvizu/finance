namespace Finance.Features.RecurringExpenses;

public interface IRecurringExpenseService
{
    Task<RecurringExpenseResponse> CreateAsync(SaveRecurringExpenseRequest request, Guid userId);
    Task<IReadOnlyList<RecurringExpenseResponse>> GetAllAsync(Guid userId);
    Task<RecurringExpenseResponse?> GetByIdAsync(Guid id, Guid userId);
    Task<RecurringExpenseResponse> UpdateByIdAsync(Guid id, SaveRecurringExpenseRequest request, Guid userId);
    Task<bool> DeleteByIdAsync(Guid id, Guid userId);
    // Generates the expenses still missing up to the current month
    Task<GenerateRecurringExpensesResponse> GenerateAsync(Guid userId);
}
