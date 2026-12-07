namespace Finance.Features.CreditCards;

public interface ICreditCardService
{
    Task<IReadOnlyList<CreditCardResponse>> GetAllAsync(Guid userId);
    Task<CreditCardResponse?> GetByAccountIdAsync(Guid accountId, Guid userId);
    Task<CreditCardResponse> SaveAsync(Guid accountId, SaveCreditCardRequest request, Guid userId);
    Task<bool> DeleteAsync(Guid accountId, Guid userId);
}
