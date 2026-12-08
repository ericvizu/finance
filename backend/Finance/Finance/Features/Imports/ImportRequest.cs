using System.ComponentModel.DataAnnotations;

namespace Finance.Features.Imports;

// POST api/import: every row is saved, or none (one invalid row -> 400 naming its line)
public record ImportRequest(
    [Required(ErrorMessage = "Rows are mandatory.")]
    [Length(1, 1000, ErrorMessage = "Import from 1 to 1000 rows.")]
    IReadOnlyList<ImportRowRequest>? Rows
);
