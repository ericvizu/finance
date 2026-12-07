namespace Finance.Features.Summary;

// What is settled with each person in the month: GET api/summary/people?year=2026&month=12.
// Every Person account comes in (zero when nothing happened); Total = sum of the balances
public record PeopleBalanceResponse(
    int Year,
    int Month,
    decimal Total,
    IReadOnlyList<PersonBalanceResponse> People
);
