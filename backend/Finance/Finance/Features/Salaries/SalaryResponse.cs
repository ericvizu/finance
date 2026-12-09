namespace Finance.Features.Salaries;

public record SalaryResponse(
    Guid Id,
    string Name,
    decimal GrossAmount,
    decimal NetAmount,
    DateOnly StartDate,
    DateOnly? EndDate,
    // How the net is received (the salary's recurring income); null when not set
    Guid? AccountId = null,
    int? PayDay = null,
    Guid? CategoryId = null
);