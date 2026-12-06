using Finance.DTOs.Salary;
using Finance.Entities;
using Finance.Exceptions;
using Finance.Interfaces;

namespace Finance.Services;

public class SalaryService : ISalaryService
{
    private readonly ISalaryRepository _repository;

    public SalaryService(ISalaryRepository repository)
    {
        _repository = repository;
    }

    // DTO value types are nullable only so [Required] can reject missing fields;
    // the request is validated before reaching the service, so `!.Value` is safe here
    public async Task<SalaryResponse?> CreateAsync(CreateSalaryRequest request, Guid userId)
    {
        ValidateDates(request.StartDate!.Value, request.EndDate);

        var salary = new Salary
        {
            UserId = userId,
            Name = request.Name,
            GrossAmount = request.GrossAmount!.Value,
            NetAmount = request.NetAmount!.Value,
            StartDate = request.StartDate!.Value,
            EndDate = request.EndDate
        };
        
        _repository.Add(salary);
        await _repository.SaveChangesAsync();
        return MapToResponse(salary);
    }

    public async Task<IEnumerable<SalaryResponse>> GetAllByUserIdAsync(Guid userId)
    {
        var response = await _repository.GetAllByUserIdAsync(userId);
        return response.Select(MapToResponse);
    }

    public async Task<IEnumerable<SalaryResponse>> GetActiveByUserIdAsync(Guid userId)
    {
        var response = await _repository.GetActiveByUserIdAsync(userId);
        return response.Select(MapToResponse);
    }

    public async Task<SalaryResponse?> GetByIdAsync(Guid id, Guid userId)
    {
        var result =  await _repository.GetByIdAsync(id, userId);
        return result == null ? null : MapToResponse(result);
    }

    public async Task<SalaryResponse?> UpdateByIdAsync(Guid id, UpdateSalaryRequest request, Guid userId)
    {
        ValidateDates(request.StartDate!.Value, request.EndDate);

        var salary = await _repository.GetByIdAsync(id, userId);
        if (salary is null) return null;

        salary.Name = request.Name;
        salary.GrossAmount = request.GrossAmount!.Value;
        salary.NetAmount = request.NetAmount!.Value;
        salary.StartDate = request.StartDate!.Value;
        salary.EndDate = request.EndDate;
        
        salary.UpdatedAt = DateTime.UtcNow;

        await _repository.SaveChangesAsync();

        return MapToResponse(salary);
    }

    public async Task<bool> DeleteByIdAsync(Guid id, Guid userId)
    {
        var salary = await _repository.GetByIdAsync(id, userId);
        if (salary is null) return false;

        // The payslips (and the incomes they generated) are the history of the salary
        if (await _repository.HasPayslipsAsync(id))
            throw new ConflictException("This salary has payslips and can't be deleted; set an end date instead.");

        _repository.Remove(salary);
        return await _repository.SaveChangesAsync();
    }
    
    // Auxiliary method

    private static SalaryResponse MapToResponse(Salary salary)
    {
        return new SalaryResponse(
            salary.Id,
            salary.Name,
            salary.GrossAmount,
            salary.NetAmount,
            salary.StartDate,
            salary.EndDate
        );
    }
    
    private static void ValidateDates(DateOnly startDate, DateOnly? endDate)
    {
        if (endDate < startDate)
            throw new ArgumentException("End date cannot be earlier than start date.");
    }
}