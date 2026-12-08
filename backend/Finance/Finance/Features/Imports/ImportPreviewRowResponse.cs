using Finance.Enums;

namespace Finance.Features.Imports;

// One row of the file as it will be imported. Line = the line in the spreadsheet (the header is line 1).
// Type is Expense or Income (null when Tipo is invalid). AccountId / CategoryId are null when the name isn't known:
// the name is then in UnknownAccounts / UnknownCategories of the preview. An empty CategoryName = no category.
// Errors = the other problems of the row; a row is ready when it has no errors and every name is known
public record ImportPreviewRowResponse(
    int Line,
    DateOnly? Date,
    CategoryType? Type,
    string Description,
    decimal? Amount,
    string AccountName,
    Guid? AccountId,
    string CategoryName,
    Guid? CategoryId,
    IReadOnlyList<ImportRowError> Errors
);
