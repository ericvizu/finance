using Finance.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finance.Features.Imports;

// Batch entry from a spreadsheet: download the template, send it filled to see the preview, then import the rows
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ImportController : BaseApiController
{
    private readonly IImportService _service;

    public ImportController(IImportService service)
    {
        _service = service;
    }

    // GET api/import/template?format=xlsx|csv -> the file to fill (the .xlsx lists the user's accounts and categories)
    [HttpGet("template")]
    public async Task<IActionResult> GetTemplate([FromQuery] ImportTemplateQuery query)
    {
        var (content, contentType, fileName) = await _service.GetTemplateAsync(GetUserId(), query.Format);
        return File(content, contentType, fileName);
    }

    // POST api/import/preview (multipart, field "file") -> how each row will come in; nothing is saved.
    // Not .csv / .xlsx, empty, over 2 MB or 1000 rows, or without the columns Data, Valor and Conta -> 400
    [HttpPost("preview")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(3 * 1024 * 1024)]
    public async Task<ActionResult<ImportPreviewResponse>> Preview([FromForm] ImportPreviewRequest request)
    {
        await using var stream = request.File!.OpenReadStream();
        return Ok(await _service.PreviewAsync(GetUserId(), stream, request.File.FileName));
    }

    // POST api/import -> saves every row as an expense or income, or none (400 naming the invalid line)
    [HttpPost]
    public async Task<ActionResult<ImportResultResponse>> Import([FromBody] ImportRequest request)
    {
        return Ok(await _service.ImportAsync(GetUserId(), request));
    }
}
