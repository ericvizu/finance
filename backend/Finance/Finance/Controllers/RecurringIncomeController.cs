using Finance.DTOs.RecurringIncome;
using Finance.Interfaces;
using Finance.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finance.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class RecurringIncomeController : BaseApiController
{
    private readonly IRecurringIncomeService _service;

    public RecurringIncomeController(IRecurringIncomeService service)
    {
        _service = service;
    }

    // Invalid account, category, salary or months throw ArgumentException (400); a second recurring income
    // for the same salary throws ConflictException (409), both via GlobalExceptionHandler
    [HttpPost]
    public async Task<ActionResult<RecurringIncomeResponse>> Create([FromBody] CreateRecurringIncomeRequest request)
    {
        var result = await _service.CreateAsync(request, GetUserId());
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    // Ordered by day of the month
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RecurringIncomeResponse>>> GetAll()
    {
        var result = await _service.GetAllAsync(GetUserId());
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<RecurringIncomeResponse>> GetById(Guid id)
    {
        var result = await _service.GetByIdAsync(id, GetUserId());
        if (result == null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    // Changes only the months still to generate: what was already generated stays as it is
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<RecurringIncomeResponse>> Update(Guid id, [FromBody] UpdateRecurringIncomeRequest request)
    {
        var result = await _service.UpdateByIdAsync(id, request, GetUserId());
        return Ok(result);
    }

    // Keeps the incomes and payslips already generated
    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id)
    {
        var result = await _service.DeleteByIdAsync(id, GetUserId());
        if (!result)
        {
            return NotFound();
        }

        return NoContent();
    }

    // POST api/recurringincome/generate -> generates what is missing up to the current month (Brasília time);
    // calling it again creates nothing. The app calls it when it opens
    [HttpPost("generate")]
    public async Task<ActionResult<GenerateRecurringIncomesResponse>> Generate()
    {
        var result = await _service.GenerateAsync(GetUserId());
        return Ok(result);
    }
}
