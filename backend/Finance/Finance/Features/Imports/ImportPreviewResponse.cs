namespace Finance.Features.Imports;

// How the file will be imported, before anything is saved. ReadyCount = rows that can be imported as they are;
// ErrorCount = rows with errors; the others only wait for an unknown name
public record ImportPreviewResponse(
    IReadOnlyList<ImportPreviewRowResponse> Rows,
    IReadOnlyList<ImportUnknownNameResponse> UnknownAccounts,
    IReadOnlyList<ImportUnknownNameResponse> UnknownCategories,
    int ReadyCount,
    int ErrorCount
);
