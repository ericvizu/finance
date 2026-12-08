using Finance.Entities;
using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Features.Transfers;
using Finance.Shared;
using NSubstitute;

namespace Finance.Tests.Features.Transfers;

public class TransferServiceTests
{
    private readonly ITransferRepository _transferRepository = Substitute.For<ITransferRepository>();
    private readonly IAccountRepository _accountRepository = Substitute.For<IAccountRepository>();
    private readonly TransferService _service;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Account _checking;
    private readonly Account _piggyBank;
    private readonly Account _person;
    private readonly DateOnly _date = new(2026, 12, 7);

    public TransferServiceTests()
    {
        _service = new TransferService(_transferRepository, _accountRepository);
        _checking = AddAccount("Nubank", AccountType.Bank);
        _piggyBank = AddAccount("Cofrinho", AccountType.Bank);
        _person = AddAccount("Mãe", AccountType.Person);
    }

    private Account AddAccount(string name, AccountType type)
    {
        var account = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = name, Type = type };
        _accountRepository.GetByIdAsync(account.Id, _userId).Returns(account);
        return account;
    }

    [Fact]
    public async Task CreateAsync_AddsTransferBetweenTheAccounts()
    {
        var request = new CreateTransferRequest(_checking.Id, _piggyBank.Id, 200m, _date, "Guardar");

        var result = await _service.CreateAsync(request, _userId);

        Assert.Equal(_checking.Id, result.FromAccountId);
        Assert.Equal(_piggyBank.Id, result.ToAccountId);
        Assert.Equal(200m, result.Amount);
        _transferRepository.Received(1).Add(Arg.Is<Transfer>(t =>
            t.UserId == _userId && t.FromAccountId == _checking.Id && t.ToAccountId == _piggyBank.Id));
        await _transferRepository.Received(1).SaveChangesAsync();
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenAccountsAreTheSame()
    {
        var request = new CreateTransferRequest(_checking.Id, _checking.Id, 200m, _date, "");

        var ex = await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));

        Assert.Contains("different", ex.Message);
        _transferRepository.DidNotReceive().Add(Arg.Any<Transfer>());
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenAnAccountDoesNotBelongToTheUser()
    {
        var otherAccountId = Guid.NewGuid();
        _accountRepository.GetByIdAsync(otherAccountId, _userId).Returns((Account?)null);
        var request = new CreateTransferRequest(_checking.Id, otherAccountId, 200m, _date, "");

        var ex = await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));

        Assert.Contains("not found", ex.Message);
        _transferRepository.DidNotReceive().Add(Arg.Any<Transfer>());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CreateAsync_AddsASettlement_WhenOneAccountIsAPerson(bool personIsSource)
    {
        var request = personIsSource
            ? new CreateTransferRequest(_person.Id, _checking.Id, 50m, _date, "Pix da Mãe")
            : new CreateTransferRequest(_checking.Id, _person.Id, 50m, _date, "Pix para a Mãe");

        var result = await _service.CreateAsync(request, _userId);

        Assert.Equal(50m, result.Amount);
        _transferRepository.Received(1).Add(Arg.Any<Transfer>());
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenBothAccountsArePeople()
    {
        var other = AddAccount("Vó", AccountType.Person);
        var request = new CreateTransferRequest(_person.Id, other.Id, 50m, _date, "");

        var ex = await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));

        Assert.Contains("person", ex.Message);
        _transferRepository.DidNotReceive().Add(Arg.Any<Transfer>());
    }

    [Fact]
    public async Task UpdateByIdAsync_ThrowsNotFound_WhenTransferDoesNotExist()
    {
        var id = Guid.NewGuid();
        _transferRepository.GetByIdAsync(id, _userId).Returns((Transfer?)null);
        var request = new UpdateTransferRequest(_checking.Id, _piggyBank.Id, 10m, _date, "");

        await Assert.ThrowsAsync<NotFoundException>(() => _service.UpdateByIdAsync(id, request, _userId));
    }

    [Fact]
    public async Task UpdateByIdAsync_UpdatesFields_AndCanSwapTheAccounts()
    {
        var transfer = new Transfer
        {
            Id = Guid.NewGuid(), UserId = _userId, FromAccountId = _checking.Id, ToAccountId = _piggyBank.Id,
            Amount = 200m, Date = _date, Description = "Guardar",
        };
        _transferRepository.GetByIdAsync(transfer.Id, _userId).Returns(transfer);
        var request = new UpdateTransferRequest(_piggyBank.Id, _checking.Id, 80m, _date.AddDays(1), "Resgate");

        var result = await _service.UpdateByIdAsync(transfer.Id, request, _userId);

        Assert.Equal(_piggyBank.Id, result.FromAccountId);
        Assert.Equal(_checking.Id, result.ToAccountId);
        Assert.Equal(80m, result.Amount);
        Assert.Equal("Resgate", result.Description);
        Assert.NotNull(transfer.UpdatedAt);
        await _transferRepository.Received(1).SaveChangesAsync();
    }

    [Fact]
    public async Task CreateAsync_LinksTheInvoiceItPays()
    {
        var invoiceId = Guid.NewGuid();
        var request = new CreateTransferRequest(_checking.Id, _piggyBank.Id, 70m, _date, "Fatura");

        var result = await _service.CreateAsync(request, _userId, invoiceId);

        Assert.Equal(invoiceId, result.InvoiceId);
        _transferRepository.Received(1).Add(Arg.Is<Transfer>(t => t.InvoiceId == invoiceId));
    }

    [Theory]
    // Same destination: still pays the invoice; another destination: no longer does
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task UpdateByIdAsync_KeepsTheInvoice_OnlyWhileTheDestinationIsTheSame(bool changeDestination, bool keepsInvoice)
    {
        var invoiceId = Guid.NewGuid();
        var transfer = new Transfer
        {
            Id = Guid.NewGuid(), UserId = _userId, FromAccountId = _checking.Id, ToAccountId = _piggyBank.Id,
            Amount = 70m, Date = _date, InvoiceId = invoiceId,
        };
        _transferRepository.GetByIdAsync(transfer.Id, _userId).Returns(transfer);
        var other = AddAccount("Inter", AccountType.Bank);
        var request = new UpdateTransferRequest(_checking.Id, changeDestination ? other.Id : _piggyBank.Id, 50m, _date, "");

        var result = await _service.UpdateByIdAsync(transfer.Id, request, _userId);

        Assert.Equal(keepsInvoice ? invoiceId : null, result.InvoiceId);
    }

    [Fact]
    public async Task UpdateByIdAsync_Throws_WhenAccountsBecomeTheSame()
    {
        var transfer = new Transfer { Id = Guid.NewGuid(), UserId = _userId, FromAccountId = _checking.Id, ToAccountId = _piggyBank.Id };
        _transferRepository.GetByIdAsync(transfer.Id, _userId).Returns(transfer);
        var request = new UpdateTransferRequest(_piggyBank.Id, _piggyBank.Id, 80m, _date, "");

        await Assert.ThrowsAsync<ArgumentException>(() => _service.UpdateByIdAsync(transfer.Id, request, _userId));

        Assert.Equal(_checking.Id, transfer.FromAccountId);
        await _transferRepository.DidNotReceive().SaveChangesAsync();
    }

    [Fact]
    public async Task DeleteByIdAsync_ReturnsFalse_WhenTransferDoesNotExist()
    {
        var id = Guid.NewGuid();
        _transferRepository.GetByIdAsync(id, _userId).Returns((Transfer?)null);

        Assert.False(await _service.DeleteByIdAsync(id, _userId));
        _transferRepository.DidNotReceive().Remove(Arg.Any<Transfer>());
    }

    [Fact]
    public async Task GetAllByUserIdAsync_Throws_WhenFromIsLaterThanTo()
    {
        var filter = new TransferFilter { From = new DateOnly(2026, 12, 31), To = new DateOnly(2026, 12, 1) };

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.GetAllByUserIdAsync(_userId, filter, new PaginationQuery()));
    }
}
