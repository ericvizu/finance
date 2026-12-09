namespace Finance.Features.Invoices;

// The dates that make up a month: the calendar month for most accounts and, for each card with due day and
// closing, the period of its invoice of the month (Picpay in December = 26/11 to 28/12). A card in Cards with
// no entry in Periods has no invoice in the month
public sealed record MonthScope(
    DateOnly From,
    DateOnly To,
    IReadOnlyCollection<Guid> Cards,
    IReadOnlyList<CardPeriod> Periods)
{
    public static MonthScope Calendar(DateOnly from, DateOnly to) => new(from, to, [], []);

    public bool IsCard(Guid accountId) => Cards.Contains(accountId);
}

// The invoice period of one card in the month, both days included
public sealed record CardPeriod(Guid AccountId, DateOnly From, DateOnly To);
