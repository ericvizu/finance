using Finance.Entities;

namespace Finance.Features.Payslips;

public interface IPayslipRepository
{
    // With the salary and the lines
    Task<Payslip?> GetByIdAsync(Guid id, Guid userId);
    Task<IReadOnlyList<Payslip>> GetAllByUserIdAsync(Guid userId, int? year, Guid? salaryId);
    Task<bool> ExistsForMonthAsync(Guid salaryId, int year, int month, Guid? exceptId = null);
    // Latest payslip of the salary before the month, with its lines
    Task<Payslip?> GetPreviousAsync(Guid salaryId, int year, int month, Guid userId);

    // An Advance line of the user, with its payslip
    Task<PayslipItem?> GetItemByIdAsync(Guid itemId, Guid userId);
    // How much of each advance was paid back, in any payslip; the repayment lines in exceptIds are left out
    Task<IReadOnlyDictionary<Guid, decimal>> GetRepaidAmountsAsync(
        IReadOnlyCollection<Guid> advanceIds, IReadOnlyCollection<Guid>? exceptIds = null);
    // Advance lines of payslips before the month that were not fully paid back yet, oldest first,
    // with their payslip and repayments
    Task<IReadOnlyList<PayslipItem>> GetOpenAdvancesAsync(Guid userId, int year, int month);
    Task<bool> HasRepaymentsAsync(IReadOnlyCollection<Guid> advanceIds);

    void Add(Payslip payslip);
    void AddItems(IEnumerable<PayslipItem> items);
    void Remove(Payslip payslip);

    Task<bool> SaveChangesAsync();
}
