namespace Finance.Features.Summary;

// What is settled with each person in the month: GET api/summary/people?year=2026&month=12.
// Every Person account comes in (zero when nothing happened), the biggest pending first; Total = sum of the
// balances of the month, TotalPending = sum of what is still pending (previous months and settlements included)
public record PeopleBalanceResponse(
    int Year,
    int Month,
    decimal Total,
    IReadOnlyList<PersonBalanceResponse> People,
    decimal TotalPending = 0
);
