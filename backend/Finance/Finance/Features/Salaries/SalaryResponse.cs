namespace Finance.Features.Salaries;

public record SalaryResponse(
    Guid Id,
    string Name,
    decimal GrossAmount,
    decimal NetAmount,
    DateOnly StartDate,
    DateOnly? EndDate
);