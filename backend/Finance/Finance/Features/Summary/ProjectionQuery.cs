using System.ComponentModel.DataAnnotations;

namespace Finance.Features.Summary;

// How many months ahead: GET api/summary/projection?months=6 (default 6, up to 24)
public class ProjectionQuery
{
    [Range(1, 24, ErrorMessage = "Months must be between 1 and 24.")]
    public int Months { get; set; } = 6;
}
