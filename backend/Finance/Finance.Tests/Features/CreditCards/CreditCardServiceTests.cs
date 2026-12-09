using Finance.Entities;
using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Features.CreditCards;
using Finance.Shared;
using Finance.Tests.Features.RecurringIncomes;
using NSubstitute;

namespace Finance.Tests.Features.CreditCards;

public class CreditCardServiceTests
{
    private readonly ICreditCardRepository _repository = Substitute.For<ICreditCardRepository>();
    private readonly IAccountRepository _accountRepository = Substitute.For<IAccountRepository>();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Account _card;
    private readonly CreditCardService _service;

    public CreditCardServiceTests()
    {
        // 07/12/2026 at 01h UTC is still 06/12 in Brasília
        _service = new CreditCardService(_repository, _accountRepository, new FixedTimeProvider(new DateTime(2026, 12, 7, 1, 0, 0)));
        _card = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Picpay", Type = AccountType.CreditCard };
        _accountRepository.GetByIdAsync(_card.Id, _userId).Returns(_card);
    }

    [Fact]
    public async Task SaveAsync_ThrowsNotFound_WhenAccountDoesNotBelongToTheUser()
    {
        var id = Guid.NewGuid();
        _accountRepository.GetByIdAsync(id, _userId).Returns((Account?)null);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.SaveAsync(id, new SaveCreditCardRequest(2000m, 5, 7), _userId));
    }

    [Fact]
    public async Task SaveAsync_Throws_WhenAccountIsNotACreditCard()
    {
        var bank = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Nubank conta", Type = AccountType.Bank };
        _accountRepository.GetByIdAsync(bank.Id, _userId).Returns(bank);

        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.SaveAsync(bank.Id, new SaveCreditCardRequest(2000m, 5, 7), _userId));

        Assert.Contains("CreditCard", ex.Message);
        _repository.DidNotReceive().Add(Arg.Any<CreditCard>());
    }

    [Fact]
    public async Task SaveAsync_CreatesSettings_WithTheOpenInvoiceInBrasiliaTime()
    {
        _repository.GetByAccountIdAsync(_card.Id, _userId).Returns((CreditCard?)null);

        var result = await _service.SaveAsync(_card.Id, new SaveCreditCardRequest(2000m, 5, 7), _userId);

        Assert.Equal("Picpay", result.AccountName);
        Assert.Equal(2000m, result.CreditLimit);
        // Today is 06/12 in Brasília: the invoice closes 29/12 and is due 05/01
        Assert.Equal(new DateOnly(2026, 12, 29), result.EstimatedClosingDate);
        Assert.Equal(new DateOnly(2027, 1, 5), result.EstimatedDueDate);
        _repository.Received(1).Add(Arg.Is<CreditCard>(c => c.AccountId == _card.Id && c.DueDay == 5));
        await _repository.Received(1).SaveChangesAsync();
    }

    [Fact]
    public async Task SaveAsync_ReplacesExistingSettings()
    {
        var existing = new CreditCard { AccountId = _card.Id, Account = _card, CreditLimit = 1000m, DueDay = 10, ClosingDaysBeforeDue = 5 };
        _repository.GetByAccountIdAsync(_card.Id, _userId).Returns(existing);

        var result = await _service.SaveAsync(_card.Id, new SaveCreditCardRequest(3500m, 5, 7), _userId);

        Assert.Equal(3500m, existing.CreditLimit);
        Assert.Equal(5, existing.DueDay);
        Assert.Equal(7, existing.ClosingDaysBeforeDue);
        Assert.NotNull(existing.UpdatedAt);
        Assert.Equal(5, result.DueDay);
        _repository.DidNotReceive().Add(Arg.Any<CreditCard>());
    }

    [Fact]
    public async Task DeleteAsync_ReturnsFalse_WhenThereAreNoSettings()
    {
        _repository.GetByAccountIdAsync(_card.Id, _userId).Returns((CreditCard?)null);

        Assert.False(await _service.DeleteAsync(_card.Id, _userId));
        _repository.DidNotReceive().Remove(Arg.Any<CreditCard>());
    }

    [Fact]
    public async Task SaveAsync_EstimatesTheClosingInBusinessDays_WhenAsked()
    {
        _repository.GetByAccountIdAsync(_card.Id, _userId).Returns((CreditCard?)null);

        var result = await _service.SaveAsync(
            _card.Id, new SaveCreditCardRequest(2000m, 5, 4, ClosingInBusinessDays: true), _userId);

        Assert.True(result.ClosingInBusinessDays);
        // Due Tuesday 05/01/2027: 4 business days before is 29/12 (New Year's Day doesn't count)
        Assert.Equal(new DateOnly(2026, 12, 29), result.EstimatedClosingDate);
        _repository.Received(1).Add(Arg.Is<CreditCard>(c => c.ClosingInBusinessDays && c.ClosingDaysBeforeDue == 4));
    }

    [Fact]
    public async Task SaveAsync_CountsCalendarDays_WhenTheOptionIsLeftOut()
    {
        var existing = new CreditCard { AccountId = _card.Id, Account = _card, CreditLimit = 1000m, DueDay = 5, ClosingDaysBeforeDue = 4, ClosingInBusinessDays = true };
        _repository.GetByAccountIdAsync(_card.Id, _userId).Returns(existing);

        var result = await _service.SaveAsync(_card.Id, new SaveCreditCardRequest(1000m, 5, 7), _userId);

        Assert.False(existing.ClosingInBusinessDays);
        Assert.False(result.ClosingInBusinessDays);
    }
}
