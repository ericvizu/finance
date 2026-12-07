using System.ComponentModel.DataAnnotations;

namespace Finance.Features.Summary;

// Year of the summary: GET api/summary/yearly?year=2026 (required)
public class YearlySummaryQuery
{
    [Range(2000, 2100, ErrorMessage = "Year must be between 2000 and 2100.")]
    public int Year { get; set; }
}
