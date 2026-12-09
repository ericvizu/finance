using Finance.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finance.Features.Tags;

// Tags: what a purchase is (Coca, Monster), apart from its category
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TagController : BaseApiController
{
    private readonly ITagService _tagService;

    public TagController(ITagService tagService)
    {
        _tagService = tagService;
    }

    // Name or alias already used by a tag or category -> 409 via GlobalExceptionHandler
    [HttpPost]
    public async Task<ActionResult<TagResponse>> Create([FromBody] SaveTagRequest request)
    {
        var result = await _tagService.CreateAsync(request, GetUserId());
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TagResponse>>> GetAll()
    {
        return Ok(await _tagService.GetAllByUserIdAsync(GetUserId()));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TagResponse>> GetById(Guid id)
    {
        var result = await _tagService.GetByIdAsync(id, GetUserId());
        return result == null ? NotFound() : Ok(result);
    }

    // How much went to each tag in the period: GET api/tag/totals?from=2026-12-01&to=2026-12-31
    // (tags with nothing in the period are left out)
    [HttpGet("totals")]
    public async Task<ActionResult<IReadOnlyList<TagTotalResponse>>> GetTotals(
        [FromQuery] DateOnly from, [FromQuery] DateOnly to)
    {
        return Ok(await _tagService.GetTotalsAsync(GetUserId(), from, to));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<TagResponse>> Update(Guid id, [FromBody] SaveTagRequest request)
    {
        var result = await _tagService.UpdateByIdAsync(id, request, GetUserId());
        return result == null ? NotFound() : Ok(result);
    }

    // The expenses and items with the tag stay, without it
    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id)
    {
        return await _tagService.DeleteByIdAsync(id, GetUserId()) ? NoContent() : NotFound();
    }

    // Turns a subcategory into a tag (e.g. Comida > Coca-Cola -> tag "Coca" in Comida > Bebidas)
    [HttpPost("from-category/{categoryId:guid}")]
    public async Task<ActionResult<TagResponse>> ConvertCategory(
        Guid categoryId, [FromBody] ConvertCategoryToTagRequest request)
    {
        var result = await _tagService.ConvertCategoryAsync(categoryId, request, GetUserId());
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }
}
