using Finance.Entities;

namespace Finance.Features.CreditCards;

public interface ICreditCardRepository
{
    // With the account (for its name); only when the account is the user's
    Task<CreditCard?> GetByAccountIdAsync(Guid accountId, Guid userId);
    Task<IReadOnlyList<CreditCard>> GetAllByUserIdAsync(Guid userId);
    void Add(CreditCard creditCard);
    void Remove(CreditCard creditCard);

    Task<bool> SaveChangesAsync();
}
