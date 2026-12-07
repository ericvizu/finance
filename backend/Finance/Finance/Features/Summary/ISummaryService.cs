namespace Finance.Features.Summary;

public interface ISummaryService
{
    Task<MonthlySummaryResponse> GetMonthlyAsync(Guid userId, int year, int month);
    Task<PeopleBalanceResponse> GetPeopleBalanceAsync(Guid userId, int year, int month);
    Task<YearlySummaryResponse> GetYearlyAsync(Guid userId, int year);
}
