using Finance.Data;
using Finance.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Features.CreditCards;

public class CreditCardRepository : ICreditCardRepository
{
    private readonly AppDbContext _context;

    public CreditCardRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<CreditCard?> GetByAccountIdAsync(Guid accountId, Guid userId)
    {
        return await _context.CreditCards
            .Include(c => c.Account)
            .FirstOrDefaultAsync(c => c.AccountId == accountId && c.Account.UserId == userId);
    }

    // Ordered by the card name, like a list of cards
    public async Task<IReadOnlyList<CreditCard>> GetAllByUserIdAsync(Guid userId)
    {
        return await _context.CreditCards
            .AsNoTracking()
            .Include(c => c.Account)
            .Where(c => c.Account.UserId == userId)
            .OrderBy(c => c.Account.Name)
            .ToListAsync();
    }

    public void Add(CreditCard creditCard)
    {
        _context.CreditCards.Add(creditCard);
    }

    public void Remove(CreditCard creditCard)
    {
        _context.CreditCards.Remove(creditCard);
    }

    public async Task<bool> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync() > 0;
    }
}
