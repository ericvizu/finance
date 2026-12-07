using Finance.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finance.Features.Transfers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TransferController : BaseApiController
{
    private readonly ITransferService _transferService;

    public TransferController(ITransferService transferService)
    {
        _transferService = transferService;
    }

    // Same account on both sides, an account of another user or a person account -> 400 via GlobalExceptionHandler
    [HttpPost]
    public async Task<ActionResult<TransferResponse>> Create([FromBody] CreateTransferRequest request)
    {
        var result = await _transferService.CreateAsync(request, GetUserId());
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    // Optional filters: ?from=2026-01-01&to=2026-01-31&accountId=... (either side)
    // Pagination: &page=1&pageSize=20 (max 100)
    [HttpGet]
    public async Task<ActionResult<PagedResponse<TransferResponse>>> GetAll([FromQuery] TransferFilter filter, [FromQuery] PaginationQuery pagination)
    {
        var result = await _transferService.GetAllByUserIdAsync(GetUserId(), filter, pagination);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TransferResponse>> GetById(Guid id)
    {
        var result = await _transferService.GetByIdAsync(id, GetUserId());
        if (result is null)
        {
            return NotFound();
        }
        return Ok(result);
    }

    // Not found -> 404 and invalid accounts -> 400, both via GlobalExceptionHandler
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<TransferResponse>> Update(Guid id, [FromBody] UpdateTransferRequest request)
    {
        var result = await _transferService.UpdateByIdAsync(id, request, GetUserId());
        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id)
    {
        var success = await _transferService.DeleteByIdAsync(id, GetUserId());
        if (!success)
        {
            return NotFound();
        }
        return NoContent();
    }
}
