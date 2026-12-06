using Finance.DTOs.Summary;

namespace Finance.Interfaces;

public interface ISummaryService
{
    Task<MonthlySummaryResponse> GetMonthlyAsync(Guid userId, int year, int month);
}
