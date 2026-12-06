using Finance.Enums;

namespace Finance.Entities;

// One line of a payslip (e.g. "INSS" 450.00 as Deduction)
public class PayslipItem
{
    public Guid Id { get; set; } // PK

    public Guid PayslipId { get; set; } // FK from Payslip
    public Payslip Payslip { get; set; } = null!;

    public PayslipItemType Type { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }

    // Advance only: in how many months it is planned to be paid back
    public int? InstallmentCount { get; set; }

    // AdvanceRepayment only: the Advance item (of an earlier payslip) this line pays back
    public Guid? AdvanceId { get; set; }
    public PayslipItem? Advance { get; set; }
    public ICollection<PayslipItem> Repayments { get; set; } = new List<PayslipItem>();
}
