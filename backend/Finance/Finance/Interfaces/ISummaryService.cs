using Finance.DTOs.Summary;

namespace Finance.Interfaces;

public interface ISummaryService
{
    Task<MonthlySummaryResponse> GetMonthlyAsync(Guid userId, int year, int month);
    Task<PeopleBalanceResponse> GetPeopleBalanceAsync(Guid userId, int year, int month);
    Task<YearlySummaryResponse> GetYearlyAsync(Guid userId, int year);
}
