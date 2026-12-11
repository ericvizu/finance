using Finance.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finance.Features.RecurringTransfers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class RecurringTransferController : BaseApiController
{
    private readonly IRecurringTransferService _service;

    public RecurringTransferController(IRecurringTransferService service)
    {
        _service = service;
    }

    // Invalid accounts, recurring income, amount or months throw ArgumentException (400) via GlobalExceptionHandler
    [HttpPost]
    public async Task<ActionResult<RecurringTransferResponse>> Create([FromBody] SaveRecurringTransferRequest request)
    {
        var result = await _service.CreateAsync(request, GetUserId());
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    // Ordered by day of the month
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RecurringTransferResponse>>> GetAll()
    {
        return Ok(await _service.GetAllAsync(GetUserId()));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<RecurringTransferResponse>> GetById(Guid id)
    {
        var result = await _service.GetByIdAsync(id, GetUserId());
        return result == null ? NotFound() : Ok(result);
    }

    // Changes only the months still to generate: what was already generated stays as it is
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<RecurringTransferResponse>> Update(Guid id, [FromBody] SaveRecurringTransferRequest request)
    {
        return Ok(await _service.UpdateByIdAsync(id, request, GetUserId()));
    }

    // POST api/recurringtransfer/generate -> generates what is missing up to the current month (Brasília time),
    // after the recurring incomes; calling it again creates nothing. The app calls it when it opens
    [HttpPost("generate")]
    public async Task<ActionResult<GenerateRecurringTransfersResponse>> Generate()
    {
        return Ok(await _service.GenerateAsync(GetUserId()));
    }

    // Keeps the transfers already generated
    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id)
    {
        return await _service.DeleteByIdAsync(id, GetUserId()) ? NoContent() : NotFound();
    }
}
