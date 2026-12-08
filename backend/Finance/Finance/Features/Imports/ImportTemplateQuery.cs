using System.ComponentModel.DataAnnotations;

namespace Finance.Features.Imports;

// GET api/import/template?format=xlsx (default) or csv
public class ImportTemplateQuery
{
    [RegularExpression("^(csv|xlsx)$", ErrorMessage = "Format must be csv or xlsx.")]
    public string Format { get; set; } = "xlsx";
}
