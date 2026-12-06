using System.Security.Claims;
using Finance.DTOs.Expense;
using Finance.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finance.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ExpenseController : ControllerBase
{
    private readonly IExpenseService _expenseService;

    public ExpenseController(IExpenseService expenseService)
    {
        _expenseService = expenseService;
    }

    private Guid GetUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.Parse(userIdClaim!);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateExpenseRequest request)
    {
        var userId = GetUserId();
        var result = await _expenseService.CreateAsync(request, userId);

        if (result is null)
        {
            return BadRequest();
        }
        
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var userId = GetUserId();
        var result = await _expenseService.GetAllByUserIdAsync(userId);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById([FromRoute] Guid id)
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
    public async Task<IActionResult> GetAllByAAccount([FromRoute] Guid accountId)
    {
        var userId = GetUserId();
        var result = await _expenseService.GetAllByAccountAsync(accountId, userId);
        return Ok(result);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update([FromRoute] Guid id, [FromBody] UpdateExpenseRequest request)
    {
        // Not found -> 404 and invalid account -> 400, both via GlobalExceptionHandler
        var userId = GetUserId();
        var result = await _expenseService.UpdateByIdAsync(id, request, userId);

        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete([FromRoute] Guid id)
    {
        var userId = GetUserId();
        var success = await _expenseService.DeleteByIdAsync(id, userId);

        if (!success) return NotFound();

        return NoContent();
    }
}