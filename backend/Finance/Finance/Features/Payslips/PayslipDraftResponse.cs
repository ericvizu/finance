namespace Finance.Features.Payslips;

// Suggested payslip for a month: the gross of the salary, pay date, account, category and deductions
// copied from the previous payslip, plus the pending installments of open advances. Nothing is saved
public record PayslipDraftResponse(
    Guid SalaryId,
    int Year,
    int Month,
    DateOnly PayDate,
    Guid? AccountId,
    Guid? CategoryId,
    decimal GrossAmount,
    decimal NetAmount,
    IReadOnlyList<PayslipDraftItemResponse> Items
);
