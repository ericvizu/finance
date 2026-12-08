namespace Finance.Features.Summary;

// The months after the current one (Brasília), the next first; TotalRemaining = what is expected to be left in them
public record ProjectionResponse(
    IReadOnlyList<ProjectionMonthResponse> Months,
    decimal TotalRemaining
);
