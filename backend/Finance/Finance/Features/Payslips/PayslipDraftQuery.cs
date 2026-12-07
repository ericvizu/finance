using System.ComponentModel.DataAnnotations;

namespace Finance.Features.Payslips;

// GET api/payslip/draft?salaryId=...&year=2027&month=1
public class PayslipDraftQuery
{
    [Required(ErrorMessage = "Salary ID is mandatory.")]
    public Guid? SalaryId { get; set; }

    [Range(2000, 2100, ErrorMessage = "Year must be between 2000 and 2100.")]
    public int Year { get; set; }

    [Range(1, 12, ErrorMessage = "Month must be between 1 and 12.")]
    public int Month { get; set; }
}
