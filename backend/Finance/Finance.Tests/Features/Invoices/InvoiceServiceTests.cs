using Finance.Entities;
using Finance.Enums;
using Finance.Features.CreditCards;
using Finance.Features.Invoices;
using Finance.Tests.Features.RecurringIncomes;
using Microsoft.EntityFrameworkCore.Storage;
using NSubstitute;

namespace Finance.Tests.Features.Invoices;

public class InvoiceServiceTests
{
    private readonly IInvoiceRepository _repository = Substitute.For<IInvoiceRepository>();
    private readonly ICreditCardRepository _creditCardRepository = Substitute.For<ICreditCardRepository>();
    private readonly IDbContextTransaction _transaction = Substitute.For<IDbContextTransaction>();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Account _card;
    private readonly InvoiceService _service;

    public InvoiceServiceTests()
    {
        // 08/12/2026 at 02h UTC is still 07/12 in Brasília
        _service = new InvoiceService(_repository, _creditCardRepository, new FixedTimeProvider(new DateTime(2026, 12, 8, 2, 0, 0)));
        _card = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Picpay", Type = AccountType.CreditCard };
        _repository.BeginGenerationAsync(_userId).Returns(_transaction);
        _repository.GetDailyExpensesAsync(default!, default, default).ReturnsForAnyArgs([]);
        _repository.GetDailyIncomesAsync(default!, default, default).ReturnsForAnyArgs([]);
        _repository.GetPaidAsync(default!).ReturnsForAnyArgs(new Dictionary<Guid, decimal>());
    }

    private Invoice Invoice(string closing, string due) => new()
    {
        Id = Guid.NewGuid(),
        AccountId = _card.Id,
        Account = _card,
        ClosingDate = DateOnly.Parse(closing),
        DueDate = DateOnly.Parse(due),
    };

    [Fact]
    public async Task GenerateAsync_CreatesTheMissingInvoicesOfEveryCard_InOneTransaction()
    {
        var other = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Nubank", Type = AccountType.CreditCard };
        _creditCardRepository.GetAllByUserIdAsync(_userId).Returns(
        [
            new CreditCard { AccountId = _card.Id, Account = _card, DueDay = 5, ClosingDaysBeforeDue = 7 },
            new CreditCard { AccountId = other.Id, Account = other, DueDay = 10, ClosingDaysBeforeDue = 7 },
        ]);
        _repository.GetByAccountIdAsync(_card.Id).Returns([]);
        _repository.GetMovementRangeAsync(_card.Id).Returns((new DateOnly(2026, 11, 10), new DateOnly(2026, 12, 1)));
        // Up to date: the open invoice of the Nubank already exists
        _repository.GetByAccountIdAsync(other.Id).Returns([new Invoice { AccountId = other.Id, ClosingDate = new DateOnly(2027, 1, 3), DueDate = new DateOnly(2027, 1, 10) }]);
        _repository.GetMovementRangeAsync(other.Id).Returns(((DateOnly?)null, (DateOnly?)null));

        var result = await _service.GenerateAsync(_userId);

        // Today is 07/12 in Brasília: the Picpay gets the invoice of the purchase (closing 28/11) and the open one
        Assert.Equal(2, result.Created);
        _repository.Received(1).Add(Arg.Is<Invoice>(i => i.AccountId == _card.Id && i.ClosingDate == new DateOnly(2026, 11, 28) && i.DueDate == new DateOnly(2026, 12, 5)));
        _repository.Received(1).Add(Arg.Is<Invoice>(i => i.AccountId == _card.Id && i.ClosingDate == new DateOnly(2026, 12, 29) && i.DueDate == new DateOnly(2027, 1, 5)));
        _repository.DidNotReceive().Add(Arg.Is<Invoice>(i => i.AccountId == other.Id));
        await _repository.Received(1).SaveChangesAsync();
        await _transaction.Received(1).CommitAsync();
    }

    [Fact]
    public async Task GenerateAsync_CreatesNothing_WithoutCards()
    {
        _creditCardRepository.GetAllByUserIdAsync(_userId).Returns([]);

        var result = await _service.GenerateAsync(_userId);

        Assert.Equal(0, result.Created);
        _repository.DidNotReceive().Add(Arg.Any<Invoice>());
    }

    [Fact]
    public async Task GetAllAsync_ReturnsTheNewestDueDateFirst()
    {
        var november = Invoice("2026-11-28", "2026-12-05");
        var december = Invoice("2026-12-29", "2027-01-05");
        _repository.GetAllByUserIdAsync(_userId, null).Returns([november, december]);

        var result = await _service.GetAllAsync(_userId, null);

        Assert.Equal([december.Id, november.Id], result.Select(i => i.Id));
        Assert.Equal(InvoiceStatus.Open, result[0].Status);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsEmpty_WithoutInvoices()
    {
        _repository.GetAllByUserIdAsync(_userId, null).Returns([]);

        Assert.Empty(await _service.GetAllAsync(_userId, null));
        await _repository.DidNotReceiveWithAnyArgs().GetDailyExpensesAsync(default!, default, default);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNull_WhenTheInvoiceDoesNotBelongToTheUser()
    {
        var id = Guid.NewGuid();
        _repository.GetByIdAsync(id, _userId).Returns((Invoice?)null);

        Assert.Null(await _service.GetByIdAsync(id, _userId));
    }

    [Fact]
    public async Task GetByIdAsync_StartsThePeriodOnThePreviousInvoiceClosing()
    {
        var november = Invoice("2026-11-28", "2026-12-05");
        var december = Invoice("2026-12-29", "2027-01-05");
        _repository.GetByIdAsync(december.Id, _userId).Returns(december);
        _repository.GetAllByUserIdAsync(_userId, _card.Id).Returns([november, december]);

        var result = await _service.GetByIdAsync(december.Id, _userId);

        Assert.NotNull(result);
        Assert.Equal(new DateOnly(2026, 11, 28), result.PeriodStart);
    }
}
