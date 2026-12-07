namespace Finance.Features.Payslips;

public record PayslipResponse(
    Guid Id,
    Guid SalaryId,
    string SalaryName,
    int Year,
    int Month,
    DateOnly PayDate,
    Guid AccountId,
    Guid? CategoryId,
    decimal GrossAmount,
    decimal TotalEarnings,   // earnings + advances
    decimal TotalDeductions, // deductions + advance repayments
    decimal NetAmount,       // gross + earnings - deductions: the amount of the generated income
    Guid IncomeId,
    DateTime CreatedAt,
    IReadOnlyList<PayslipItemResponse> Items // in the order they were sent
);
