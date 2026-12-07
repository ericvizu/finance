using Finance.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finance.Features.RecurringExpenses;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class RecurringExpenseController : BaseApiController
{
    private readonly IRecurringExpenseService _service;

    public RecurringExpenseController(IRecurringExpenseService service)
    {
        _service = service;
    }

    // Invalid account, category or months throw ArgumentException (400) via GlobalExceptionHandler
    [HttpPost]
    public async Task<ActionResult<RecurringExpenseResponse>> Create([FromBody] SaveRecurringExpenseRequest request)
    {
        var result = await _service.CreateAsync(request, GetUserId());
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    // Ordered by day of the month
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RecurringExpenseResponse>>> GetAll()
    {
        var result = await _service.GetAllAsync(GetUserId());
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<RecurringExpenseResponse>> GetById(Guid id)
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
    public async Task<ActionResult<RecurringExpenseResponse>> Update(Guid id, [FromBody] SaveRecurringExpenseRequest request)
    {
        var result = await _service.UpdateByIdAsync(id, request, GetUserId());
        return Ok(result);
    }

    // Keeps the expenses already generated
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

    // POST api/recurringexpense/generate -> generates what is missing up to the current month (Brasília time);
    // calling it again creates nothing. The app calls it when it opens
    [HttpPost("generate")]
    public async Task<ActionResult<GenerateRecurringExpensesResponse>> Generate()
    {
        var result = await _service.GenerateAsync(GetUserId());
        return Ok(result);
    }
}
