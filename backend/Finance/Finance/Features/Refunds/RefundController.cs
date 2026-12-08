using Finance.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finance.Features.Refunds;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class RefundController : BaseApiController
{
    private readonly IRefundService _service;

    public RefundController(IRefundService service)
    {
        _service = service;
    }

    // POST api/refund { expenseId } refunds what is left of the expense today, in its account; amount, date,
    // account and description are optional. Invalid -> 400; installment or nothing left to refund -> 409
    [HttpPost]
    public async Task<ActionResult<RefundResponse>> Create([FromBody] CreateRefundRequest request)
    {
        var result = await _service.CreateAsync(request, GetUserId());
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    // GET api/refund?expenseId=... -> the refunds of that expense (404 when the expense doesn't exist)
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RefundResponse>>> GetByExpense([FromQuery] Guid expenseId)
    {
        var result = await _service.GetByExpenseAsync(expenseId, GetUserId());
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<RefundResponse>> GetById(Guid id)
    {
        var result = await _service.GetByIdAsync(id, GetUserId());
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<RefundResponse>> Update(Guid id, [FromBody] UpdateRefundRequest request)
    {
        var result = await _service.UpdateAsync(id, request, GetUserId());
        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id)
    {
        var result = await _service.DeleteAsync(id, GetUserId());
        if (!result)
        {
            return NotFound();
        }

        return NoContent();
    }
}
