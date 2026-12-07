using System.ComponentModel.DataAnnotations;

namespace Finance.Features.Summary;

// Month of a summary: GET api/summary/monthly?year=2026&month=12 (both required); also used by api/summary/people
public class MonthlySummaryQuery
{
    [Range(2000, 2100, ErrorMessage = "Year must be between 2000 and 2100.")]
    public int Year { get; set; }

    [Range(1, 12, ErrorMessage = "Month must be between 1 and 12.")]
    public int Month { get; set; }
}
