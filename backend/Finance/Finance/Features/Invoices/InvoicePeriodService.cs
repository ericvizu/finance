using Finance.Features.CreditCards;

namespace Finance.Features.Invoices;

// Reads the cards (due day and closing estimate) and their invoices for InvoiceCalendar
public class InvoicePeriodService : IInvoicePeriodService
{
    private readonly ICreditCardRepository _creditCardRepository;
    private readonly IInvoiceRepository _invoiceRepository;

    public InvoicePeriodService(ICreditCardRepository creditCardRepository, IInvoiceRepository invoiceRepository)
    {
        _creditCardRepository = creditCardRepository;
        _invoiceRepository = invoiceRepository;
    }

    public async Task<InvoiceCalendar> GetCalendarAsync(Guid userId)
    {
        var cards = await _creditCardRepository.GetAllByUserIdAsync(userId);
        if (cards.Count == 0)
        {
            return InvoiceCalendar.Empty;
        }

        var invoices = await _invoiceRepository.GetAllByUserIdAsync(userId);
        return new InvoiceCalendar(cards.Select(card => new InvoiceCalendar.Card(
            card.AccountId,
            card.DueDay,
            card.ClosingDaysBeforeDue,
            invoices.Where(i => i.AccountId == card.AccountId).Select(i => (i.ClosingDate, i.DueDate)).ToList())).ToList());
    }
}

// The months of the user's cards: which invoice period makes up each month (InvoiceMonths) and where the
// installments of a card purchase fall
public sealed class InvoiceCalendar
{
    public sealed record Card(Guid AccountId, int DueDay, int ClosingDaysBeforeDue, IReadOnlyList<(DateOnly Closing, DateOnly Due)> Invoices);

    public static readonly InvoiceCalendar Empty = new([]);

    private readonly Dictionary<Guid, Card> _cards;

    public InvoiceCalendar(IReadOnlyList<Card> cards)
    {
        _cards = cards.ToDictionary(c => c.AccountId);
    }

    // The calendar month plus the invoice of the month of each card
    public MonthScope Month(int year, int month)
    {
        var first = new DateOnly(year, month, 1);
        var periods = new List<CardPeriod>();
        foreach (var card in _cards.Values)
        {
            var ofTheMonth = InvoiceMonths
                .Periods(card.Invoices, card.DueDay, card.ClosingDaysBeforeDue, first.AddMonths(-1), first.AddMonths(2))
                .Where(p => p.Month == first)
                .ToList();
            if (ofTheMonth.Count > 0)
            {
                periods.Add(new CardPeriod(card.AccountId, ofTheMonth.Min(p => p.Start), ofTheMonth.Max(p => p.End)));
            }
        }
        return new MonthScope(first, first.AddMonths(1).AddDays(-1), _cards.Keys.ToList(), periods);
    }

    // The invoice month of a date on a card with due day and closing (a purchase on 29/12 on Picpay is January);
    // null for any other account (the calendar month)
    public DateOnly? InvoiceMonthOf(Guid accountId, DateOnly date)
    {
        if (!_cards.TryGetValue(accountId, out var card))
        {
            return null;
        }

        return InvoiceMonths
            .Periods(card.Invoices, card.DueDay, card.ClosingDaysBeforeDue, date, date)
            .First(p => p.Contains(date))
            .Month;
    }

    // One installment per invoice on a card with due day and closing; null for any other account (one per month)
    public IReadOnlyList<DateOnly>? InstallmentDates(Guid accountId, DateOnly firstDate, int count)
    {
        return _cards.TryGetValue(accountId, out var card)
            ? InvoiceMonths.InstallmentDates(card.Invoices, card.DueDay, card.ClosingDaysBeforeDue, firstDate, count)
            : null;
    }
}
