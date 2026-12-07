using Finance.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finance.Features.Invoices;

// Invoices of the credit cards: generated from the due day and closing estimate, totals from the card's
// purchases in each period, real dates adjustable, paid with a transfer
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class InvoiceController : BaseApiController
{
    private readonly IInvoiceService _invoiceService;

    public InvoiceController(IInvoiceService invoiceService)
    {
        _invoiceService = invoiceService;
    }

    // Creates the invoices still missing (up to the open one and covering every purchase); safe to call
    // again, it then creates nothing
    [HttpPost("generate")]
    public async Task<ActionResult<GenerateInvoicesResponse>> Generate()
    {
        return Ok(await _invoiceService.GenerateAsync(GetUserId()));
    }

    // Newest due date first; only one card when accountId is informed
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<InvoiceResponse>>> GetAll([FromQuery] Guid? accountId)
    {
        return Ok(await _invoiceService.GetAllAsync(GetUserId(), accountId));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<InvoiceResponse>> GetById(Guid id)
    {
        var result = await _invoiceService.GetByIdAsync(id, GetUserId());
        if (result is null)
        {
            return NotFound();
        }
        return Ok(result);
    }

    // The real closing and due dates. Unknown invoice -> 404 and dates out of order -> 400, both via
    // GlobalExceptionHandler
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<InvoiceResponse>> Update(Guid id, [FromBody] UpdateInvoiceRequest request)
    {
        return Ok(await _invoiceService.UpdateAsync(id, request, GetUserId()));
    }

    // Pays the invoice with a transfer to the card and returns it with the new totals. Unknown invoice -> 404;
    // invalid source account or nothing left to pay -> 400
    [HttpPost("{id:guid}/payments")]
    public async Task<ActionResult<InvoiceResponse>> Pay(Guid id, [FromBody] PayInvoiceRequest request)
    {
        return Ok(await _invoiceService.PayAsync(id, request, GetUserId()));
    }
}
