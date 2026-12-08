namespace Finance.Features.Imports;

public interface IImportService
{
    Task<ImportPreviewResponse> PreviewAsync(Guid userId, Stream file, string fileName);
}
