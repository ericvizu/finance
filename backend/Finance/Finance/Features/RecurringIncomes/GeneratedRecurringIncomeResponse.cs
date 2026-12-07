namespace Finance.Features.RecurringIncomes;

// One month generated from a recurring income: an income, or a payslip (whose net is the income)
public record GeneratedRecurringIncomeResponse(
    Guid RecurringIncomeId,
    string Description,
    int Year,
    int Month,
    Guid? IncomeId,
    Guid? PayslipId,
    decimal Amount
);
