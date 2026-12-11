using Finance.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finance.Features.Shortcuts;

// Shortcuts: ready-made entries that fill the quick entry with one click
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ShortcutController : BaseApiController
{
    private readonly IShortcutService _shortcutService;

    public ShortcutController(IShortcutService shortcutService)
    {
        _shortcutService = shortcutService;
    }

    // Repeated name -> 409; account, category or tag not the user's, or more than 12 -> 400
    [HttpPost]
    public async Task<ActionResult<ShortcutResponse>> Create([FromBody] SaveShortcutRequest request)
    {
        var result = await _shortcutService.CreateAsync(request, GetUserId());
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    // In button order
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ShortcutResponse>>> GetAll()
    {
        return Ok(await _shortcutService.GetAllByUserIdAsync(GetUserId()));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ShortcutResponse>> GetById(Guid id)
    {
        var result = await _shortcutService.GetByIdAsync(id, GetUserId());
        return result == null ? NotFound() : Ok(result);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ShortcutResponse>> Update(Guid id, [FromBody] SaveShortcutRequest request)
    {
        var result = await _shortcutService.UpdateByIdAsync(id, request, GetUserId());
        return result == null ? NotFound() : Ok(result);
    }

    // Every shortcut, in the new order: PUT api/shortcut/order { "ids": [...] }
    [HttpPut("order")]
    public async Task<ActionResult<IReadOnlyList<ShortcutResponse>>> Reorder([FromBody] ReorderShortcutsRequest request)
    {
        return Ok(await _shortcutService.ReorderAsync(request.Ids!, GetUserId()));
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id)
    {
        return await _shortcutService.DeleteByIdAsync(id, GetUserId()) ? NoContent() : NotFound();
    }
}
