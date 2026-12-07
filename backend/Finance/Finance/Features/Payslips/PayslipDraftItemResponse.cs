using Finance.Enums;

namespace Finance.Features.Payslips;

// A suggested line: same fields as PayslipItemRequest, ready to be sent back
public record PayslipDraftItemResponse(
    PayslipItemType Type,
    string Description,
    decimal Amount,
    int? InstallmentCount,
    Guid? AdvanceId
);
