namespace Finance.Features.RecurringIncomes;

public record RecurringIncomeResponse(
    Guid Id,
    string Description,
    decimal? Amount,          // null when linked to a salary
    decimal EstimatedAmount,  // Amount, or the salary's net: what enters each month (for the monthly total)
    int DayOfMonth,
    Guid AccountId,
    Guid? CategoryId,
    Guid? SalaryId,
    string? SalaryName,
    DateOnly StartMonth,      // first day of the month
    DateOnly? EndMonth,
    DateOnly? LastGeneratedMonth,
    bool IsActive,            // no end, or the end month hasn't passed
    DateTime CreatedAt
);
