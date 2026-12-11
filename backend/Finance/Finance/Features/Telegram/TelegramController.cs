using Finance.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finance.Features.Telegram;

// The user's Telegram chat: link it with a one-time code, unlink, refresh the pinned summary now
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TelegramController : BaseApiController
{
    private readonly ITelegramLinkService _linkService;

    public TelegramController(ITelegramLinkService linkService)
    {
        _linkService = linkService;
    }

    [HttpGet]
    public async Task<ActionResult<TelegramStatusResponse>> GetStatus()
    {
        return Ok(await _linkService.GetStatusAsync(GetUserId()));
    }

    // A code that works for 10 minutes: open the link on the phone and tap Start
    [HttpPost("link")]
    public async Task<ActionResult<TelegramLinkCodeResponse>> CreateLinkCode()
    {
        return Ok(await _linkService.CreateLinkCodeAsync(GetUserId()));
    }

    // 404 when no chat is linked
    [HttpDelete]
    public async Task<ActionResult> Unlink()
    {
        return await _linkService.UnlinkAsync(GetUserId()) ? NoContent() : NotFound();
    }

    // The pinned summary is refreshed on the bot's next round (seconds); 404 when no chat is linked
    [HttpPost("refresh")]
    public async Task<ActionResult> Refresh()
    {
        return await _linkService.RequestRefreshAsync(GetUserId()) ? Accepted() : NotFound();
    }
}
