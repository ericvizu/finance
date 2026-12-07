using System.Globalization;
using Finance.Entities;
using Finance.Features.CreditCards;
using Finance.Features.Transfers;
using Finance.Shared;

namespace Finance.Features.Invoices;

public class InvoiceService : IInvoiceService
{
    private readonly IInvoiceRepository _repository;
    private readonly ICreditCardRepository _creditCardRepository;
    private readonly ITransferService _transferService;
    private readonly TimeProvider _timeProvider;

    public InvoiceService(
        IInvoiceRepository repository,
        ICreditCardRepository creditCardRepository,
        ITransferService transferService,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _creditCardRepository = creditCardRepository;
        _transferService = transferService;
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

    // The real dates the bank shows. They must keep the card's invoices in order: the closing and the due date
    // stay between those of the previous and next invoices (the periods depend on the closings). The next
    // invoices generated follow these dates
    public async Task<InvoiceResponse> UpdateAsync(Guid id, UpdateInvoiceRequest request, Guid userId)
    {
        var invoice = await _repository.GetByIdAsync(id, userId)
            ?? throw new NotFoundException("Invoice not found.");
        var closing = request.ClosingDate!.Value;
        var due = request.DueDate!.Value;

        if (due <= closing)
        {
            throw new ArgumentException("Due date must be after the closing date.");
        }

        var cardInvoices = await _repository.GetByAccountIdAsync(invoice.AccountId);
        var previous = cardInvoices.LastOrDefault(i => i.ClosingDate < invoice.ClosingDate);
        var next = cardInvoices.FirstOrDefault(i => i.ClosingDate > invoice.ClosingDate);

        if ((previous is not null && closing <= previous.ClosingDate) || (next is not null && closing >= next.ClosingDate))
        {
            throw new ArgumentException("Closing date must be after the previous invoice's closing and before the next one's.");
        }
        if ((previous is not null && due <= previous.DueDate) || (next is not null && due >= next.DueDate))
        {
            throw new ArgumentException("Due date must be after the previous invoice's due date and before the next one's.");
        }

        invoice.ClosingDate = closing;
        invoice.DueDate = due;
        invoice.UpdatedAt = DateTime.UtcNow;
        await _repository.SaveChangesAsync();

        return (await GetByIdAsync(id, userId))!;
    }

    // A transfer from another account to the card, linked to the invoice (the same rules as any transfer:
    // the user's accounts, not a person, not the card itself). Without an amount it pays what is left
    public async Task<InvoiceResponse> PayAsync(Guid id, PayInvoiceRequest request, Guid userId)
    {
        var invoice = await GetByIdAsync(id, userId)
            ?? throw new NotFoundException("Invoice not found.");

        var amount = request.Amount
            ?? (invoice.Remaining > 0 ? invoice.Remaining : throw new ArgumentException("This invoice has nothing left to pay."));
        var description = string.IsNullOrWhiteSpace(request.Description)
            ? $"Fatura {invoice.AccountName} {invoice.DueDate.ToString("MM/yyyy", CultureInfo.InvariantCulture)}"
            : request.Description.Trim();

        await _transferService.CreateAsync(
            new CreateTransferRequest(
                request.FromAccountId,
                invoice.AccountId,
                amount,
                request.Date ?? BrasiliaClock.Today(_timeProvider),
                description),
            userId,
            invoice.Id);

        return (await GetByIdAsync(id, userId))!;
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
