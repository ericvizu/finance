using Finance.DTOs.Common;
using Finance.DTOs.Income;
using Finance.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finance.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class IncomeController : BaseApiController
{
    private readonly IIncomeService _incomeService;

    public IncomeController(IIncomeService incomeService)
    {
        _incomeService = incomeService;
    }

    // Invalid account or category -> 400 via GlobalExceptionHandler
    [HttpPost]
    public async Task<ActionResult<IncomeResponse>> Create([FromBody] CreateIncomeRequest request)
    {
        var result = await _incomeService.CreateAsync(request, GetUserId());
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    // Optional filters: ?from=2026-01-01&to=2026-01-31&accountId=...&categoryId=...
    // Pagination: &page=1&pageSize=20 (max 100)
    [HttpGet]
    public async Task<ActionResult<PagedResponse<IncomeResponse>>> GetAll([FromQuery] TransactionFilter filter, [FromQuery] PaginationQuery pagination)
    {
        var result = await _incomeService.GetAllByUserIdAsync(GetUserId(), filter, pagination);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<IncomeResponse>> GetById(Guid id)
    {
        var result = await _incomeService.GetByIdAsync(id, GetUserId());
        if (result is null)
        {
            return NotFound();
        }
        return Ok(result);
    }

    [HttpGet("account/{accountId:guid}")]
    public async Task<ActionResult<IEnumerable<IncomeResponse>>> GetAllByAccount(Guid accountId)
    {
        var result = await _incomeService.GetAllByAccountAsync(accountId, GetUserId());
        return Ok(result);
    }

    // Not found -> 404 and invalid account/category -> 400, both via GlobalExceptionHandler
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<IncomeResponse>> Update(Guid id, [FromBody] UpdateIncomeRequest request)
    {
        var result = await _incomeService.UpdateByIdAsync(id, request, GetUserId());
        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id)
    {
        var success = await _incomeService.DeleteByIdAsync(id, GetUserId());
        if (!success)
        {
            return NotFound();
        }
        return NoContent();
    }
}
