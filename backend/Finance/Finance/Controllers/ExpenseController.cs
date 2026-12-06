using Finance.DTOs.Common;
using Finance.DTOs.Expense;
using Finance.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finance.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ExpenseController : BaseApiController
{
    private readonly IExpenseService _expenseService;

    public ExpenseController(IExpenseService expenseService)
    {
        _expenseService = expenseService;
    }

    [HttpPost]
    public async Task<ActionResult<ExpenseResponse>> Create([FromBody] CreateExpenseRequest request)
    {
        // Invalid account or category -> 400 via GlobalExceptionHandler
        var userId = GetUserId();
        var result = await _expenseService.CreateAsync(request, userId);

        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    // Optional filters: ?from=2026-01-01&to=2026-01-31&accountId=...&categoryId=...
    // Pagination: &page=1&pageSize=20 (max 100)
    [HttpGet]
    public async Task<ActionResult<PagedResponse<ExpenseResponse>>> GetAll([FromQuery] TransactionFilter filter, [FromQuery] PaginationQuery pagination)
    {
        var userId = GetUserId();
        var result = await _expenseService.GetAllByUserIdAsync(userId, filter, pagination);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ExpenseResponse>> GetById([FromRoute] Guid id)
    {
        var userId = GetUserId();
        var result = await _expenseService.GetByIdAsync(id, userId);
        if (result is null)
        {
            return NotFound();
        }
        
        return Ok(result);
    }

    [HttpGet("account/{accountId:guid}")]
    public async Task<ActionResult<IEnumerable<ExpenseResponse>>> GetAllByAccount([FromRoute] Guid accountId)
    {
        var userId = GetUserId();
        var result = await _expenseService.GetAllByAccountAsync(accountId, userId);
        return Ok(result);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ExpenseResponse>> Update([FromRoute] Guid id, [FromBody] UpdateExpenseRequest request)
    {
        // Not found -> 404 and invalid account -> 400, both via GlobalExceptionHandler
        var userId = GetUserId();
        var result = await _expenseService.UpdateByIdAsync(id, request, userId);

        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete([FromRoute] Guid id)
    {
        var userId = GetUserId();
        var success = await _expenseService.DeleteByIdAsync(id, userId);

        if (!success) return NotFound();

        return NoContent();
    }
}