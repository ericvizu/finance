using System.ComponentModel.DataAnnotations;

namespace Finance.DTOs.Common;

// Query string pagination: ?page=2&pageSize=50
public class PaginationQuery
{
    [Range(1, int.MaxValue, ErrorMessage = "Page must be greater than zero.")]
    public int Page { get; set; } = 1;

    [Range(1, 100, ErrorMessage = "Page size must be between 1 and 100.")]
    public int PageSize { get; set; } = 20;
}
