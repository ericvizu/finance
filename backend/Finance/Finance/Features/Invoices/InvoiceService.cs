using Finance.Entities;
using Finance.Features.CreditCards;
using Finance.Shared;

namespace Finance.Features.Invoices;

public class InvoiceService : IInvoiceService
{
    private readonly IInvoiceRepository _repository;
    private readonly ICreditCardRepository _creditCardRepository;
    private readonly TimeProvider _timeProvider;

    public InvoiceService(
        IInvoiceRepository repository,
        ICreditCardRepository creditCardRepository,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _creditCardRepository = creditCardRepository;
        _timeProvider = timeProvider;
    }

    // Creates the invoices still missing for every card with due day and closing estimate (see
    // InvoiceSchedule.Missing). Calling it again creates nothing; it runs under a per-user lock, and the
    // unique (card, due date) index stops a duplicate anyway
    public async Task<GenerateInvoicesResponse> GenerateAsync(Guid userId)
    {
        await using var transaction = await _repository.BeginGenerationAsync(userId);
        var today = BrasiliaClock.Today(_timeProvider);
        var created = 0;

        foreach (var card in await _creditCardRepository.GetAllByUserIdAsync(userId))
        {
            var invoices = await _repository.GetByAccountIdAsync(card.AccountId);
            var (first, last) = await _repository.GetMovementRangeAsync(card.AccountId);
            var missing = InvoiceSchedule.Missing(
                invoices.Select(i => (i.ClosingDate, i.DueDate)).ToList(),
                today, first, last, card.DueDay, card.ClosingDaysBeforeDue);

            foreach (var (closing, due) in missing)
            {
                _repository.Add(new Invoice { AccountId = card.AccountId, ClosingDate = closing, DueDate = due });
                created++;
            }
        }

        await _repository.SaveChangesAsync();
        await transaction.CommitAsync();
        return new GenerateInvoicesResponse(created);
    }

    // Newest due date first
    public async Task<IReadOnlyList<InvoiceResponse>> GetAllAsync(Guid userId, Guid? accountId)
    {
        var invoices = await _repository.GetAllByUserIdAsync(userId, accountId);
        return (await BuildAsync(invoices)).OrderByDescending(i => i.DueDate).ToList();
    }

    // The other invoices of the card are needed too: the period starts on the previous one's closing
    public async Task<InvoiceResponse?> GetByIdAsync(Guid id, Guid userId)
    {
        var invoice = await _repository.GetByIdAsync(id, userId);
        if (invoice is null)
        {
            return null;
        }

        var cardInvoices = await _repository.GetAllByUserIdAsync(userId, invoice.AccountId);
        return (await BuildAsync(cardInvoices)).First(i => i.Id == id);
    }

    // Totals of every invoice from the card's expenses and incomes by day (two queries for all of them)
    private async Task<IReadOnlyList<InvoiceResponse>> BuildAsync(IReadOnlyList<Invoice> invoices)
    {
        if (invoices.Count == 0)
        {
            return [];
        }

        var accountIds = invoices.Select(i => i.AccountId).Distinct().ToList();
        var from = InvoiceSchedule.PeriodStart(null, invoices.Min(i => i.ClosingDate));
        var to = invoices.Max(i => i.ClosingDate);
        var expenses = await _repository.GetDailyExpensesAsync(accountIds, from, to);
        var incomes = await _repository.GetDailyIncomesAsync(accountIds, from, to);
        var paid = await _repository.GetPaidAsync(invoices.Select(i => i.Id).ToList());

        return InvoiceCalculator.Build(invoices, expenses, incomes, paid, BrasiliaClock.Today(_timeProvider));
    }
}
