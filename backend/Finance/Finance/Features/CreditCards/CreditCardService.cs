using Finance.Entities;
using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Shared;

namespace Finance.Features.CreditCards;

public class CreditCardService : ICreditCardService
{
    private readonly ICreditCardRepository _repository;
    private readonly IAccountRepository _accountRepository;
    private readonly TimeProvider _timeProvider;

    public CreditCardService(
        ICreditCardRepository repository,
        IAccountRepository accountRepository,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _accountRepository = accountRepository;
        _timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<CreditCardResponse>> GetAllAsync(Guid userId)
    {
        var today = BrasiliaClock.Today(_timeProvider);
        var cards = await _repository.GetAllByUserIdAsync(userId);
        return cards.Select(c => MapToResponse(c, c.Account.Name, today)).ToList();
    }

    public async Task<CreditCardResponse?> GetByAccountIdAsync(Guid accountId, Guid userId)
    {
        var card = await _repository.GetByAccountIdAsync(accountId, userId);
        return card == null ? null : MapToResponse(card, card.Account.Name, BrasiliaClock.Today(_timeProvider));
    }

    // Creates the settings or replaces them. Unknown account -> 404; not a credit card -> 400
    // DTO value types are nullable only so [Required] can reject missing fields, so `!.Value` is safe here
    public async Task<CreditCardResponse> SaveAsync(Guid accountId, SaveCreditCardRequest request, Guid userId)
    {
        var account = await _accountRepository.GetByIdAsync(accountId, userId)
            ?? throw new NotFoundException("Account not found.");

        if (account.Type != AccountType.CreditCard)
        {
            throw new ArgumentException("Credit card settings need an account of type CreditCard.");
        }

        var card = await _repository.GetByAccountIdAsync(accountId, userId);
        if (card is null)
        {
            card = new CreditCard { AccountId = accountId };
            _repository.Add(card);
        }
        else
        {
            card.UpdatedAt = DateTime.UtcNow;
        }

        card.CreditLimit = request.CreditLimit!.Value;
        card.DueDay = request.DueDay!.Value;
        card.ClosingDaysBeforeDue = request.ClosingDaysBeforeDue!.Value;
        card.ClosingInBusinessDays = request.ClosingInBusinessDays ?? false;

        await _repository.SaveChangesAsync();
        return MapToResponse(card, account.Name, BrasiliaClock.Today(_timeProvider));
    }

    public async Task<bool> DeleteAsync(Guid accountId, Guid userId)
    {
        var card = await _repository.GetByAccountIdAsync(accountId, userId);
        if (card is null)
        {
            return false;
        }

        _repository.Remove(card);
        return await _repository.SaveChangesAsync();
    }

    private static CreditCardResponse MapToResponse(CreditCard card, string accountName, DateOnly today)
    {
        var (closing, due) = InvoiceDates.OpenInvoice(today, card.DueDay, ClosingRule.Of(card));
        return new CreditCardResponse(
            card.AccountId,
            accountName,
            card.CreditLimit,
            card.DueDay,
            card.ClosingDaysBeforeDue,
            card.ClosingInBusinessDays,
            closing,
            due
        );
    }
}
