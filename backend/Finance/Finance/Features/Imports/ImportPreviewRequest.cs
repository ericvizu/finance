using System.ComponentModel.DataAnnotations;

namespace Finance.Features.Imports;

// POST api/import/preview (multipart): the filled template, .csv or .xlsx, up to 2 MB and 1000 rows
public class ImportPreviewRequest
{
    [Required(ErrorMessage = "The file is mandatory.")]
    public IFormFile? File { get; set; }
}
