namespace Finance.Features.Imports;

public interface IImportService
{
    Task<(byte[] Content, string ContentType, string FileName)> GetTemplateAsync(Guid userId, string format);
    Task<ImportPreviewResponse> PreviewAsync(Guid userId, Stream file, string fileName);
    Task<ImportResultResponse> ImportAsync(Guid userId, ImportRequest request);
}
