using Finance.Entities;

namespace Finance.Features.Salaries;

public interface ISalaryRepository
{
    Task<Salary?> GetByIdAsync(Guid id, Guid userId);
    Task<IEnumerable<Salary>> GetAllByUserIdAsync(Guid userId);
    Task<IEnumerable<Salary>> GetActiveByUserIdAsync(Guid userId);
    Task<bool> HasPayslipsAsync(Guid salaryId);
    
    void Add(Salary salary);
    void Remove(Salary salary);
    
    Task<bool> SaveChangesAsync();
}