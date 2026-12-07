using Finance.DTOs.Payslip;
using Finance.Interfaces;
using Finance.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finance.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PayslipController : BaseApiController
{
    private readonly IPayslipService _service;

    public PayslipController(IPayslipService service)
    {
        _service = service;
    }

    // Invalid salary, account, category or lines throw ArgumentException (400); a second payslip
    // for the same salary and month throws ConflictException (409), both via GlobalExceptionHandler
    [HttpPost]
    public async Task<ActionResult<PayslipResponse>> Create([FromBody] CreatePayslipRequest request)
    {
        var result = await _service.CreateAsync(request, GetUserId());
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    // GET api/payslip?year=2027&salaryId=... (both optional) -> most recent month first
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PayslipResponse>>> GetAll(
        [FromQuery] int? year, [FromQuery] Guid? salaryId)
    {
        var result = await _service.GetAllAsync(GetUserId(), year, salaryId);
        return Ok(result);
    }

    // GET api/payslip/draft?salaryId=...&year=2027&month=1 -> suggested payslip for the month (nothing is saved)
    [HttpGet("draft")]
    public async Task<ActionResult<PayslipDraftResponse>> GetDraft([FromQuery] PayslipDraftQuery query)
    {
        var result = await _service.GetDraftAsync(query.SalaryId!.Value, query.Year, query.Month, GetUserId());
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PayslipResponse>> GetById(Guid id)
    {
        var result = await _service.GetByIdAsync(id, GetUserId());
        if (result == null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    // Also updates the generated income (amount = net, date = pay date, account and category)
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<PayslipResponse>> Update(Guid id, [FromBody] UpdatePayslipRequest request)
    {
        var result = await _service.UpdateByIdAsync(id, request, GetUserId());
        return Ok(result);
    }

    // Also deletes the generated income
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
}
