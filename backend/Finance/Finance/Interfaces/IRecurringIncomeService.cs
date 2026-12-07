using Finance.DTOs.RecurringIncome;

namespace Finance.Interfaces;

public interface IRecurringIncomeService
{
    Task<RecurringIncomeResponse> CreateAsync(CreateRecurringIncomeRequest request, Guid userId);
    Task<IReadOnlyList<RecurringIncomeResponse>> GetAllAsync(Guid userId);
    Task<RecurringIncomeResponse?> GetByIdAsync(Guid id, Guid userId);
    Task<RecurringIncomeResponse> UpdateByIdAsync(Guid id, UpdateRecurringIncomeRequest request, Guid userId);
    Task<bool> DeleteByIdAsync(Guid id, Guid userId);
    // Generates the incomes and payslips still missing up to the current month
    Task<GenerateRecurringIncomesResponse> GenerateAsync(Guid userId);
}
