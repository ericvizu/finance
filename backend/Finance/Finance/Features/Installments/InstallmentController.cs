using Finance.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finance.Features.Installments;

// Purchases in installments: each one becomes an expense per month ("4 de 6"), changed only through here
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class InstallmentController : BaseApiController
{
    private readonly IInstallmentService _installmentService;

    public InstallmentController(IInstallmentService installmentService)
    {
        _installmentService = installmentService;
    }

    // Invalid account or category, or less than one cent per installment -> 400 via GlobalExceptionHandler
    [HttpPost]
    public async Task<ActionResult<InstallmentResponse>> Create([FromBody] SaveInstallmentRequest request)
    {
        var result = await _installmentService.CreateAsync(request, GetUserId());
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    // The ones still running first, then the finished ones
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<InstallmentResponse>>> GetAll()
    {
        return Ok(await _installmentService.GetAllAsync(GetUserId()));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<InstallmentResponse>> GetById(Guid id)
    {
        var result = await _installmentService.GetByIdAsync(id, GetUserId());
        if (result is null)
        {
            return NotFound();
        }
        return Ok(result);
    }

    // Replaces the purchase and makes the installments again. Unknown purchase -> 404
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<InstallmentResponse>> Update(Guid id, [FromBody] SaveInstallmentRequest request)
    {
        return Ok(await _installmentService.UpdateAsync(id, request, GetUserId()));
    }

    // Deletes the purchase with all its installments
    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id)
    {
        var success = await _installmentService.DeleteAsync(id, GetUserId());
        if (!success)
        {
            return NotFound();
        }
        return NoContent();
    }
}
