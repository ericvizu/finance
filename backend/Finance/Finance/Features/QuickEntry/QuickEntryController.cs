using Finance.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finance.Features.QuickEntry;

// The quick entry's rules on the server (used by the Telegram bot). Parse only: nothing is saved here
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class QuickEntryController : BaseApiController
{
    private readonly IQuickEntryService _service;
    private readonly TimeProvider _timeProvider;

    public QuickEntryController(IQuickEntryService service, TimeProvider timeProvider)
    {
        _service = service;
        _timeProvider = timeProvider;
    }

    // What "8,75 coca picpay" would save, and what is missing to save it
    [HttpPost("parse")]
    public async Task<ActionResult<QuickEntryPreview>> Parse(QuickEntryParseRequest request)
    {
        var today = request.Date ?? BrasiliaClock.Today(_timeProvider);
        return Ok(await _service.PreviewAsync(GetUserId(), request.Text!, today));
    }
}
