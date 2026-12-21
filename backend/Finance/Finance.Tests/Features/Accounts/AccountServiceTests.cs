using Finance.Entities;
using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Shared;
using Finance.Tests.Features.RecurringIncomes;
using NSubstitute;

namespace Finance.Tests.Features.Accounts;

public class AccountServiceTests
{
    private readonly IAccountRepository _repository = Substitute.For<IAccountRepository>();
    private readonly AccountService _service;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly DateOnly _today = new(2026, 12, 8);

    public AccountServiceTests()
    {
        _service = new AccountService(_repository, new FixedTimeProvider(new DateTime(2026, 12, 8, 15, 0, 0)));
    }

    [Fact]
    public async Task CreateAsync_ReturnsNull_WhenNameAlreadyExists()
    {
        _repository.ExistsByNameAsync("Nubank", _userId).Returns(true);

        var result = await _service.CreateAsync(new CreateAccountRequest("Nubank"), _userId);

        Assert.Null(result);
        _repository.DidNotReceive().Add(Arg.Any<Account>());
    }

    [Fact]
    public async Task CreateAsync_AddsAccountForTheUser()
    {
        _repository.ExistsByNameAsync("Nubank", _userId).Returns(false);

        var result = await _service.CreateAsync(new CreateAccountRequest("Nubank"), _userId);

        Assert.NotNull(result);
        Assert.Equal("Nubank", result.Name);
        _repository.Received(1).Add(Arg.Is<Account>(a => a.UserId == _userId && a.Name == "Nubank"));
        await _repository.Received(1).SaveChangesAsync();
    }

    [Fact]
    public async Task CreateAsync_UsesZeroInitialBalance_WhenNotInformed()
    {
        var result = await _service.CreateAsync(new CreateAccountRequest("Nubank"), _userId);

        Assert.NotNull(result);
        Assert.Equal(0m, result.InitialBalance);
    }

    [Fact]
    public async Task CreateAsync_KeepsInformedInitialBalance()
    {
        var result = await _service.CreateAsync(new CreateAccountRequest("Nubank", -150.75m), _userId);

        Assert.NotNull(result);
        Assert.Equal(-150.75m, result.InitialBalance);
    }

    [Fact]
    public async Task CreateAsync_UsesBankType_WhenNotInformed()
    {
        var result = await _service.CreateAsync(new CreateAccountRequest("Nubank"), _userId);

        Assert.NotNull(result);
        Assert.Equal(AccountType.Bank, result.Type);
    }

    [Fact]
    public async Task CreateAsync_KeepsInformedType()
    {
        var result = await _service.CreateAsync(new CreateAccountRequest("Nubank Card", Type: AccountType.CreditCard), _userId);

        Assert.NotNull(result);
        Assert.Equal(AccountType.CreditCard, result.Type);
        _repository.Received(1).Add(Arg.Is<Account>(a => a.Type == AccountType.CreditCard));
    }

    [Fact]
    public async Task GetAllByUserIdAsync_PassesTypeFilterToRepository()
    {
        var card = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Nubank Card", Type = AccountType.CreditCard };
        _repository.GetAllByUserIdAsync(_userId, AccountType.CreditCard).Returns([card]);

        var result = (await _service.GetAllByUserIdAsync(_userId, AccountType.CreditCard)).ToList();

        var item = Assert.Single(result);
        Assert.Equal(AccountType.CreditCard, item.Type);
        await _repository.Received(1).GetAllByUserIdAsync(_userId, AccountType.CreditCard);
    }

    [Fact]
    public async Task UpdateByIdAsync_KeepsType_WhenNotInformed()
    {
        var account = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Wallet", Type = AccountType.Cash };
        _repository.GetByIdAsync(account.Id, _userId).Returns(account);

        var result = await _service.UpdateByIdAsync(account.Id, new UpdateAccountRequest("Wallet"), _userId);

        Assert.NotNull(result);
        Assert.Equal(AccountType.Cash, result.Type);
    }

    [Fact]
    public async Task UpdateByIdAsync_ChangesType_WhenInformed()
    {
        var account = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "John", Type = AccountType.Bank };
        _repository.GetByIdAsync(account.Id, _userId).Returns(account);

        var result = await _service.UpdateByIdAsync(account.Id, new UpdateAccountRequest("John", Type: AccountType.Person), _userId);

        Assert.NotNull(result);
        Assert.Equal(AccountType.Person, result.Type);
        Assert.Equal(AccountType.Person, account.Type);
    }

    [Fact]
    public async Task UpdateByIdAsync_KeepsInitialBalance_WhenNotInformed()
    {
        var account = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Nubank", InitialBalance = 500m };
        _repository.GetByIdAsync(account.Id, _userId).Returns(account);

        var result = await _service.UpdateByIdAsync(account.Id, new UpdateAccountRequest("Nubank"), _userId);

        Assert.NotNull(result);
        Assert.Equal(500m, result.InitialBalance);
    }

    [Fact]
    public async Task UpdateByIdAsync_ReturnsNull_WhenAccountNotFound()
    {
        var id = Guid.NewGuid();
        _repository.GetByIdAsync(id, _userId).Returns((Account?)null);

        var result = await _service.UpdateByIdAsync(id, new UpdateAccountRequest("Itaú"), _userId);

        Assert.Null(result);
    }

    [Fact]
    public async Task UpdateByIdAsync_ThrowsConflict_WhenNameIsUsedByAnotherAccount()
    {
        var account = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Nubank" };
        _repository.GetByIdAsync(account.Id, _userId).Returns(account);
        _repository.ExistsByNameAsync("Itaú", _userId).Returns(true);

        await Assert.ThrowsAsync<ConflictException>(
            () => _service.UpdateByIdAsync(account.Id, new UpdateAccountRequest("Itaú"), _userId));

        Assert.Equal("Nubank", account.Name);
        await _repository.DidNotReceive().SaveChangesAsync();
    }

    [Fact]
    public async Task UpdateByIdAsync_AllowsKeepingTheSameName()
    {
        var account = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Nubank" };
        _repository.GetByIdAsync(account.Id, _userId).Returns(account);

        var result = await _service.UpdateByIdAsync(account.Id, new UpdateAccountRequest("Nubank"), _userId);

        Assert.NotNull(result);
        await _repository.DidNotReceive().ExistsByNameAsync(Arg.Any<string>(), Arg.Any<Guid>());
        Assert.NotNull(account.UpdatedAt);
    }

    [Fact]
    public async Task DeleteByIdAsync_ThrowsConflict_WhenAccountHasTransactions()
    {
        var account = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Nubank" };
        _repository.GetByIdAsync(account.Id, _userId).Returns(account);
        _repository.HasTransactionsAsync(account.Id).Returns(true);

        await Assert.ThrowsAsync<ConflictException>(() => _service.DeleteByIdAsync(account.Id, _userId));

        _repository.DidNotReceive().Remove(Arg.Any<Account>());
    }

    [Fact]
    public async Task DeleteByIdAsync_RemovesAccount_WhenItHasNoTransactions()
    {
        var account = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Nubank" };
        _repository.GetByIdAsync(account.Id, _userId).Returns(account);
        _repository.HasTransactionsAsync(account.Id).Returns(false);

        var result = await _service.DeleteByIdAsync(account.Id, _userId);

        Assert.True(result);
        _repository.Received(1).Remove(account);
    }

    [Fact]
    public async Task GetBalanceAsync_ReturnsNull_WhenAccountNotFound()
    {
        var id = Guid.NewGuid();
        _repository.GetByIdAsync(id, _userId).Returns((Account?)null);

        var result = await _service.GetBalanceAsync(id, _userId);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetBalanceAsync_AddsIncomesAndSubtractsExpensesFromInitialBalance()
    {
        var account = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Nubank", InitialBalance = 1000m };
        _repository.GetByIdAsync(account.Id, _userId).Returns(account);
        _repository.GetTotalIncomeAsync(account.Id, _today).Returns(3500m);
        _repository.GetTotalExpenseAsync(account.Id, _today).Returns(1250.50m);

        var result = await _service.GetBalanceAsync(account.Id, _userId);

        Assert.NotNull(result);
        Assert.Equal(1000m, result.InitialBalance);
        Assert.Equal(3500m, result.TotalIncome);
        Assert.Equal(1250.50m, result.TotalExpense);
        Assert.Equal(3249.50m, result.Balance);
    }

    [Fact]
    public async Task GetBalanceAsync_AddsTransfersInAndSubtractsTransfersOut()
    {
        var account = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Nubank", InitialBalance = 1000m };
        _repository.GetByIdAsync(account.Id, _userId).Returns(account);
        _repository.GetTotalIncomeAsync(account.Id, _today).Returns(3500m);
        _repository.GetTotalExpenseAsync(account.Id, _today).Returns(1250.50m);
        _repository.GetTotalTransferInAsync(account.Id, _today).Returns(100m);
        _repository.GetTotalTransferOutAsync(account.Id, _today).Returns(600m);

        var result = await _service.GetBalanceAsync(account.Id, _userId);

        Assert.NotNull(result);
        Assert.Equal(100m, result.TotalTransferIn);
        Assert.Equal(600m, result.TotalTransferOut);
        Assert.Equal(2749.50m, result.Balance);
    }

    [Fact]
    public async Task GetBalanceAsync_CountsUpToToday_AndShowsWhatIsStillToCome()
    {
        var account = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Picpay", Type = AccountType.CreditCard };
        _repository.GetByIdAsync(account.Id, _userId).Returns(account);
        _repository.GetTotalExpenseAsync(account.Id, _today).Returns(1405.77m);
        _repository.GetChangeAfterAsync(account.Id, _today).Returns(-5774.89m);

        var result = await _service.GetBalanceAsync(account.Id, _userId);

        Assert.Equal(-1405.77m, result!.Balance);
        Assert.Equal(-5774.89m, result.Upcoming);
    }

    [Fact]
    public async Task ExternalAccount_IsNotFoundById_AndCantBeCreated()
    {
        var external = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Fora do app", Type = AccountType.External };
        _repository.GetByIdAsync(external.Id, _userId).Returns(external);

        Assert.Null(await _service.GetByIdAsync(external.Id, _userId));
        Assert.Null(await _service.GetBalanceAsync(external.Id, _userId));
        Assert.False(await _service.DeleteByIdAsync(external.Id, _userId));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.CreateAsync(new CreateAccountRequest("Outra", Type: AccountType.External), _userId));
    }

    [Fact]
    public async Task UpdateByIdAsync_ThrowsConflict_WhenAccountWithTransfersBecomesAPerson()
    {
        var account = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Nubank", Type = AccountType.Bank };
        _repository.GetByIdAsync(account.Id, _userId).Returns(account);
        _repository.HasTransfersAsync(account.Id).Returns(true);

        await Assert.ThrowsAsync<ConflictException>(() =>
            _service.UpdateByIdAsync(account.Id, new UpdateAccountRequest("Nubank", Type: AccountType.Person), _userId));

        Assert.Equal(AccountType.Bank, account.Type);
        await _repository.DidNotReceive().SaveChangesAsync();
    }

    [Fact]
    public async Task UpdateByIdAsync_ChangesTypeToPerson_WhenAccountHasNoTransfers()
    {
        var account = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Mãe", Type = AccountType.Bank };
        _repository.GetByIdAsync(account.Id, _userId).Returns(account);
        _repository.HasTransfersAsync(account.Id).Returns(false);

        var result = await _service.UpdateByIdAsync(account.Id, new UpdateAccountRequest("Mãe", Type: AccountType.Person), _userId);

        Assert.Equal(AccountType.Person, result!.Type);
    }

    [Fact]
    public async Task UpdateByIdAsync_ThrowsConflict_WhenCreditCardWithSettingsChangesType()
    {
        var account = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Picpay", Type = AccountType.CreditCard };
        _repository.GetByIdAsync(account.Id, _userId).Returns(account);
        _repository.HasCreditCardAsync(account.Id).Returns(true);

        await Assert.ThrowsAsync<ConflictException>(() =>
            _service.UpdateByIdAsync(account.Id, new UpdateAccountRequest("Picpay", Type: AccountType.Bank), _userId));

        Assert.Equal(AccountType.CreditCard, account.Type);
    }

    [Fact]
    public async Task UpdateByIdAsync_KeepsCreditCardWithSettings_WhenOnlyTheNameChanges()
    {
        var account = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Picpay", Type = AccountType.CreditCard };
        _repository.GetByIdAsync(account.Id, _userId).Returns(account);
        _repository.HasCreditCardAsync(account.Id).Returns(true);

        var result = await _service.UpdateByIdAsync(account.Id, new UpdateAccountRequest("Picpay cartão", Type: AccountType.CreditCard), _userId);

        Assert.Equal("Picpay cartão", result!.Name);
    }

    [Fact]
    public async Task DeleteByIdAsync_ReturnsFalse_WhenAccountNotFound()
    {
        var id = Guid.NewGuid();
        _repository.GetByIdAsync(id, _userId).Returns((Account?)null);

        var result = await _service.DeleteByIdAsync(id, _userId);

        Assert.False(result);
        _repository.DidNotReceive().Remove(Arg.Any<Account>());
    }

    [Fact]
    public async Task CreateAsync_KeepsThePixKey_Trimmed()
    {
        var result = await _service.CreateAsync(new CreateAccountRequest("Mãe", Type: AccountType.Person, PixKey: " mae@email.com "), _userId);

        Assert.Equal("mae@email.com", result!.PixKey);
        _repository.Received(1).Add(Arg.Is<Account>(a => a.PixKey == "mae@email.com"));
    }

    [Theory]
    [InlineData(null, "11999990000")]
    [InlineData("", null)]
    [InlineData("  ", null)]
    [InlineData("novachave", "novachave")]
    public async Task UpdateByIdAsync_KeepsThePixKeyWhenNull_AndRemovesItWhenBlank(string? sent, string? expected)
    {
        var account = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Mãe", Type = AccountType.Person, PixKey = "11999990000" };
        _repository.GetByIdAsync(account.Id, _userId).Returns(account);

        var result = await _service.UpdateByIdAsync(account.Id, new UpdateAccountRequest("Mãe", PixKey: sent), _userId);

        Assert.Equal(expected, result!.PixKey);
        Assert.Equal(expected, account.PixKey);
    }

    [Theory]
    [InlineData(AccountType.CreditCard)]
    [InlineData(AccountType.Person)]
    public async Task UpdateByIdAsync_ThrowsConflict_WhenACofrinhoBecomesCardOrPerson(AccountType type)
    {
        var account = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Porta", Type = AccountType.Bank };
        _repository.GetByIdAsync(account.Id, _userId).Returns(account);
        _repository.HasSavingsGoalAsync(account.Id).Returns(true);

        await Assert.ThrowsAsync<ConflictException>(() =>
            _service.UpdateByIdAsync(account.Id, new UpdateAccountRequest("Porta", Type: type), _userId));

        Assert.Equal(AccountType.Bank, account.Type);
    }
}
