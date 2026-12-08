using Finance.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finance.Features.Summary;

// Totals for the Month and Year screens; read only
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SummaryController : BaseApiController
{
    private readonly ISummaryService _summaryService;
    private readonly IProjectionService _projectionService;

    public SummaryController(ISummaryService summaryService, IProjectionService projectionService)
    {
        _summaryService = summaryService;
        _projectionService = projectionService;
    }

    // GET api/summary/projection?months=6 -> the next months (after the current one): what is already registered
    // plus the fixed incomes, fixed expenses and salaries still to come, and the remaining expected. Months 1 to 24
    // (default 6), otherwise 400
    [HttpGet("projection")]
    public async Task<ActionResult<ProjectionResponse>> GetProjection([FromQuery] ProjectionQuery query)
    {
        return Ok(await _projectionService.GetAsync(GetUserId(), query.Months));
    }

    // GET api/summary/monthly?year=2026&month=12 -> income, expenses and what is left of the month,
    // with totals by account and by category. Missing or invalid year/month -> 400
    [HttpGet("monthly")]
    public async Task<ActionResult<MonthlySummaryResponse>> GetMonthly([FromQuery] MonthlySummaryQuery query)
    {
        var result = await _summaryService.GetMonthlyAsync(GetUserId(), query.Year, query.Month);
        return Ok(result);
    }

    // GET api/summary/people?year=2026&month=12 -> for each Person account, what she paid for you, what you
    // paid for her and the balance (the pix of the month). Missing or invalid year/month -> 400
    [HttpGet("people")]
    public async Task<ActionResult<PeopleBalanceResponse>> GetPeopleBalance([FromQuery] MonthlySummaryQuery query)
    {
        var result = await _summaryService.GetPeopleBalanceAsync(GetUserId(), query.Year, query.Month);
        return Ok(result);
    }

    // GET api/summary/yearly?year=2026 -> the 12 months with income, expenses by account, total and what is
    // left, plus the totals of the year. Missing or invalid year -> 400
    [HttpGet("yearly")]
    public async Task<ActionResult<YearlySummaryResponse>> GetYearly([FromQuery] YearlySummaryQuery query)
    {
        var result = await _summaryService.GetYearlyAsync(GetUserId(), query.Year);
        return Ok(result);
    }
}
