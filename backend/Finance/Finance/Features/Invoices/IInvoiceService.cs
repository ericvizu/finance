namespace Finance.Features.Invoices;

public interface IInvoiceService
{
    Task<GenerateInvoicesResponse> GenerateAsync(Guid userId);
    Task<IReadOnlyList<InvoiceResponse>> GetAllAsync(Guid userId, Guid? accountId);
    Task<InvoiceResponse?> GetByIdAsync(Guid id, Guid userId);
    Task<InvoiceResponse> UpdateAsync(Guid id, UpdateInvoiceRequest request, Guid userId);
}
