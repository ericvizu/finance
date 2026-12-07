using System.ComponentModel.DataAnnotations;
using Finance.Enums;

namespace Finance.Features.Payslips;

// One line of the payslip. On update, send the Id of a line to keep it (an advance keeps its repayments);
// lines without Id are added and current lines left out of the list are removed
public record PayslipItemRequest(
    [Required(ErrorMessage = "Item type is mandatory.")]
    PayslipItemType? Type,

    [Required(ErrorMessage = "Item description is mandatory.")]
    [StringLength(100, MinimumLength = 1, ErrorMessage = "Item description must be between 1 and 100 characters.")]
    string Description,

    [Required(ErrorMessage = "Item amount is mandatory.")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Item amount must be greater than zero.")]
    decimal? Amount,

    // Advance only: in how many months it will be paid back (1 to 24)
    [Range(1, 24, ErrorMessage = "Installment count must be between 1 and 24.")]
    int? InstallmentCount = null,

    // AdvanceRepayment only: the Advance line (of an earlier payslip) being paid back
    Guid? AdvanceId = null,

    Guid? Id = null
);
