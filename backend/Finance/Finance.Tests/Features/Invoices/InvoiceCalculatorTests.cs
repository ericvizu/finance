using Finance.Entities;
using Finance.Enums;
using Finance.Features.Invoices;

namespace Finance.Tests.Features.Invoices;

public class InvoiceCalculatorTests
{
    private static readonly DateOnly Today = new(2026, 12, 7);
    private readonly Account _card = new() { Id = Guid.NewGuid(), Name = "Picpay", Type = AccountType.CreditCard };
    private readonly Invoice _november;
    private readonly Invoice _december;

    public InvoiceCalculatorTests()
    {
        _november = Invoice("2026-11-28", "2026-12-05");
        _december = Invoice("2026-12-29", "2027-01-05");
    }

    private Invoice Invoice(string closing, string due) => new()
    {
        Id = Guid.NewGuid(),
        AccountId = _card.Id,
        Account = _card,
        ClosingDate = DateOnly.Parse(closing),
        DueDate = DateOnly.Parse(due),
    };

    private DailyAmount Day(string date, decimal amount, int count = 1, Guid? accountId = null) =>
        new(accountId ?? _card.Id, DateOnly.Parse(date), amount, count);

    [Fact]
    public void Build_SplitsPurchasesByPeriod_AndSubtractsRefunds()
    {
        var expenses = new[]
        {
            Day("2026-10-27", 999m), // before the first period
            Day("2026-11-10", 100m),
            Day("2026-11-28", 50m, 2), // the closing day belongs to the next invoice
            Day("2026-12-28", 30m),
            Day("2026-12-29", 999m), // after the last period
            Day("2026-12-01", 999m, accountId: Guid.NewGuid()), // another card
        };
        var incomes = new[] { Day("2026-12-01", 20m) };

        var result = InvoiceCalculator.Build([_december, _november], expenses, incomes, new Dictionary<Guid, decimal>(), Today);

        var november = result.Single(i => i.Id == _november.Id);
        Assert.Equal(new DateOnly(2026, 10, 28), november.PeriodStart);
        Assert.Equal(100m, november.Purchases);
        Assert.Equal(100m, november.Total);
        Assert.Equal(1, november.PurchaseCount);

        var december = result.Single(i => i.Id == _december.Id);
        Assert.Equal("Picpay", december.AccountName);
        Assert.Equal(new DateOnly(2026, 11, 28), december.PeriodStart);
        Assert.Equal(80m, december.Purchases);
        Assert.Equal(20m, december.Refunds);
        Assert.Equal(60m, december.Total);
        Assert.Equal(60m, december.Remaining);
        Assert.Equal(3, december.PurchaseCount);
        Assert.Equal(InvoiceStatus.Open, december.Status);
    }

    [Theory]
    [InlineData(100, 0, InvoiceStatus.Paid)]
    [InlineData(120, -20, InvoiceStatus.Paid)]
    [InlineData(40, 60, InvoiceStatus.Closed)]
    [InlineData(0, 100, InvoiceStatus.Closed)]
    public void Build_ClosedInvoice_IsPaidOnceNothingIsLeft(decimal paid, decimal remaining, InvoiceStatus status)
    {
        var payments = new Dictionary<Guid, decimal>();
        if (paid > 0)
        {
            payments[_november.Id] = paid;
        }

        var result = InvoiceCalculator.Build([_november], [Day("2026-11-10", 100m)], [], payments, Today);

        Assert.Equal(paid, result[0].Paid);
        Assert.Equal(remaining, result[0].Remaining);
        Assert.Equal(status, result[0].Status);
    }

    [Fact]
    public void Build_ClosedInvoiceWithoutPurchases_IsPaid()
    {
        var result = InvoiceCalculator.Build([_november], [], [], new Dictionary<Guid, decimal>(), Today);

        Assert.Equal(0m, result[0].Total);
        Assert.Equal(InvoiceStatus.Paid, result[0].Status);
    }

    [Fact]
    public void Build_InvoiceIsOpen_UntilTheDayBeforeClosing()
    {
        var result = InvoiceCalculator.Build(
            [_november], [Day("2026-11-10", 100m)], [], new Dictionary<Guid, decimal>(), new DateOnly(2026, 11, 27));

        Assert.Equal(InvoiceStatus.Open, result[0].Status);
    }
}
