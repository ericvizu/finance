using Finance.Enums;

namespace Finance.Features.Payslips;

public record PayslipItemResponse(
    Guid Id,
    PayslipItemType Type,
    string Description,
    decimal Amount,
    int? InstallmentCount,
    Guid? AdvanceId,
    // Advance only: how much was already paid back (in any payslip) and how much is left
    decimal? Repaid,
    decimal? Remaining
);
