namespace Finance.DTOs.Common;

// One page of a list plus what the client needs to build the pagination controls
public record PagedResponse<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages
);
