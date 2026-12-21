using Finance.Entities;
using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Features.SavingsGoals;
using Finance.Features.Transfers;
using Finance.Shared;
using Finance.Tests.Features.RecurringIncomes;
using NSubstitute;

namespace Finance.Tests.Features.SavingsGoals;

public class SavingsGoalServiceTests
{
    private readonly ISavingsGoalRepository _repository = Substitute.For<ISavingsGoalRepository>();
    private readonly IAccountRepository _accountRepository = Substitute.For<IAccountRepository>();
    private readonly ITransferService _transferService = Substitute.For<ITransferService>();
    private readonly SavingsGoalService _service;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Account _porta;
    private readonly DateOnly _from = new(2026, 12, 1);
    private readonly DateOnly _to = new(2026, 12, 31);
    private readonly DateOnly _today = new(2026, 12, 8);

    public SavingsGoalServiceTests()
    {
        // 2026-12-08 15:00 UTC = 12:00 in Brasília
        _service = new SavingsGoalService(_repository, _accountRepository, _transferService, new FixedTimeProvider(new DateTime(2026, 12, 8, 15, 0, 0)));
        _porta = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Porta", Type = AccountType.Bank };
        _accountRepository.GetByIdAsync(_porta.Id, _userId).Returns(_porta);
    }

    private void Rows(params SavingsGoalRow[] rows)
    {
        _repository.GetRowsAsync(_userId, _from, _to, _today).Returns(rows);
        foreach (var row in rows)
        {
            _repository.GetRowsAsync(_userId, _from, _to, _today, row.AccountId).Returns([row]);
        }
    }

    private SavingsGoalRow Row(decimal? target, decimal balance, DateOnly? date = null, decimal saved = 0m) =>
        new(_porta.Id, "Porta", target, date, DateTime.UtcNow, balance, saved);

    [Fact]
    public async Task GetAllAsync_ShowsProgressAndWhatToSavePerMonth()
    {
        // 3000 left over December, January and February
        Rows(Row(4000m, 1000m, new DateOnly(2027, 2, 10), saved: 200m));

        var goal = (await _service.GetAllAsync(_userId)).Single();

        Assert.Equal(3000m, goal.Remaining);
        Assert.Equal(25m, goal.Progress);
        Assert.False(goal.Reached);
        Assert.Equal(200m, goal.SavedThisMonth);
        Assert.Equal(3, goal.MonthsLeft);
        Assert.Equal(1000m, goal.MonthlyNeeded);
    }

    [Fact]
    public async Task GetAllAsync_Reached_WhenTheBalancePassesTheGoal()
    {
        Rows(Row(500m, 650m, new DateOnly(2027, 6, 1)));

        var goal = (await _service.GetAllAsync(_userId)).Single();

        Assert.True(goal.Reached);
        Assert.Equal(0m, goal.Remaining);
        Assert.Equal(130m, goal.Progress);
        Assert.Null(goal.MonthlyNeeded);
    }

    [Fact]
    public async Task GetAllAsync_WithoutDate_HasNoMonthlyAmount_AndAPastDateCountsOneMonth()
    {
        var noDate = Row(1000m, 100m);
        var late = Row(1000m, 100m, new DateOnly(2026, 8, 1)) with { AccountId = Guid.NewGuid() };
        Rows(noDate, late);

        var goals = await _service.GetAllAsync(_userId);

        Assert.Null(goals[0].MonthsLeft);
        Assert.Null(goals[0].MonthlyNeeded);
        Assert.Equal(1, goals[1].MonthsLeft);
        Assert.Equal(900m, goals[1].MonthlyNeeded);
    }

    [Fact]
    public async Task GetAllAsync_WithoutTarget_JustShowsWhatIsSaved()
    {
        Rows(Row(null, 2500m, saved: 300m));

        var goal = (await _service.GetAllAsync(_userId)).Single();

        Assert.Null(goal.TargetAmount);
        Assert.Equal(2500m, goal.Balance);
        Assert.Equal(300m, goal.SavedThisMonth);
        Assert.Null(goal.Remaining);
        Assert.Null(goal.Progress);
        Assert.False(goal.Reached);
        Assert.Null(goal.MonthsLeft);
        Assert.Null(goal.MonthlyNeeded);
    }

    [Fact]
    public async Task SaveAsync_WithoutTarget_CreatesACofrinhoThatJustSaves()
    {
        Rows(Row(null, 0m));

        var result = await _service.SaveAsync(_porta.Id, new SaveSavingsGoalRequest(), _userId);

        _repository.Received(1).Add(Arg.Is<SavingsGoal>(g =>
            g.AccountId == _porta.Id && g.TargetAmount == null && g.TargetDate == null));
        Assert.Null(result.TargetAmount);
    }

    [Fact]
    public async Task SaveAsync_WithoutTarget_ClearsTheGoalAndItsDate()
    {
        var goal = new SavingsGoal { AccountId = _porta.Id, TargetAmount = 100m, TargetDate = new DateOnly(2027, 5, 1) };
        _repository.GetByAccountIdAsync(_porta.Id, _userId).Returns(goal);
        Rows(Row(null, 0m));

        await _service.SaveAsync(_porta.Id, new SaveSavingsGoalRequest(), _userId);

        Assert.Null(goal.TargetAmount);
        Assert.Null(goal.TargetDate);
        _repository.DidNotReceive().Remove(Arg.Any<SavingsGoal>());
    }

    [Fact]
    public async Task SaveAsync_Throws_WhenADateHasNoTarget()
    {
        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.SaveAsync(_porta.Id, new SaveSavingsGoalRequest(null, new DateOnly(2027, 3, 1)), _userId));

        Assert.Contains("needs a target amount", ex.Message);
        _repository.DidNotReceive().Add(Arg.Any<SavingsGoal>());
    }

    [Fact]
    public async Task MoveAsync_WithoutAccount_CreatesForaDoAppOnce_AndTransfersFromIt()
    {
        Rows(Row(null, 1000m));
        Account? created = null;
        _accountRepository.When(r => r.Add(Arg.Any<Account>())).Do(c => created = c.Arg<Account>());

        await _service.MoveAsync(_porta.Id, new SavingsMovementRequest(400m, _today), _userId);

        Assert.NotNull(created);
        Assert.Equal(AccountType.External, created.Type);
        Assert.Equal("Fora do app", created.Name);
        await _transferService.Received(1).CreateAsync(
            Arg.Is<CreateTransferRequest>(t =>
                t.FromAccountId == created.Id && t.ToAccountId == _porta.Id && t.Amount == 400m
                && t.Description == "Guardar: Porta"),
            _userId);
    }

    [Fact]
    public async Task MoveAsync_Withdraw_GoesToTheChosenAccount_OrToTheExistingForaDoApp()
    {
        Rows(Row(null, 1000m));
        var itau = Guid.NewGuid();
        var external = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Fora do app", Type = AccountType.External };
        _accountRepository.GetExternalAsync(_userId).Returns(external);

        await _service.MoveAsync(_porta.Id, new SavingsMovementRequest(300m, _today, Withdraw: true, OtherAccountId: itau), _userId);
        await _service.MoveAsync(_porta.Id, new SavingsMovementRequest(200m, _today, Withdraw: true), _userId);

        await _transferService.Received(1).CreateAsync(
            Arg.Is<CreateTransferRequest>(t => t.FromAccountId == _porta.Id && t.ToAccountId == itau && t.Description == "Tirar: Porta"),
            _userId);
        await _transferService.Received(1).CreateAsync(
            Arg.Is<CreateTransferRequest>(t => t.FromAccountId == _porta.Id && t.ToAccountId == external.Id && t.Amount == 200m),
            _userId);
        _accountRepository.DidNotReceive().Add(Arg.Any<Account>());
    }

    [Fact]
    public async Task MoveAsync_Throws_WhenTakingMoreThanTheCofrinhoHas_OrItIsNotACofrinho()
    {
        Rows(Row(null, 1000m));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.MoveAsync(_porta.Id, new SavingsMovementRequest(1000.01m, _today, Withdraw: true), _userId));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.MoveAsync(Guid.NewGuid(), new SavingsMovementRequest(10m, _today), _userId));
        await _transferService.DidNotReceive().CreateAsync(Arg.Any<CreateTransferRequest>(), Arg.Any<Guid>(), Arg.Any<Guid?>());
    }

    [Fact]
    public async Task SaveAsync_CreatesTheGoal_WhenTheAccountHasNone()
    {
        Rows(Row(4000m, 0m, new DateOnly(2027, 3, 1)));

        var result = await _service.SaveAsync(_porta.Id, new SaveSavingsGoalRequest(4000m, new DateOnly(2027, 3, 1)), _userId);

        _repository.Received(1).Add(Arg.Is<SavingsGoal>(g =>
            g.AccountId == _porta.Id && g.TargetAmount == 4000m && g.TargetDate == new DateOnly(2027, 3, 1)));
        await _repository.Received(1).SaveChangesAsync();
        Assert.Equal(4000m, result.TargetAmount);
    }

    [Fact]
    public async Task SaveAsync_ReplacesTheGoal_AndKeepsAnOldDateAlreadyGone()
    {
        var goal = new SavingsGoal { AccountId = _porta.Id, TargetAmount = 100m, TargetDate = new DateOnly(2026, 5, 1) };
        _repository.GetByAccountIdAsync(_porta.Id, _userId).Returns(goal);
        Rows(Row(300m, 0m, new DateOnly(2026, 5, 1)));

        await _service.SaveAsync(_porta.Id, new SaveSavingsGoalRequest(300m, new DateOnly(2026, 5, 1)), _userId);

        Assert.Equal(300m, goal.TargetAmount);
        Assert.NotNull(goal.UpdatedAt);
        _repository.DidNotReceive().Add(Arg.Any<SavingsGoal>());
    }

    [Fact]
    public async Task SaveAsync_Throws_WhenANewDateIsInAPastMonth()
    {
        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.SaveAsync(_porta.Id, new SaveSavingsGoalRequest(300m, new DateOnly(2026, 11, 30)), _userId));

        Assert.Contains("past month", ex.Message);
        _repository.DidNotReceive().Add(Arg.Any<SavingsGoal>());
    }

    [Theory]
    [InlineData(AccountType.CreditCard)]
    [InlineData(AccountType.Person)]
    public async Task SaveAsync_Throws_WhenTheAccountIsNotBankOrCash(AccountType type)
    {
        _porta.Type = type;

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.SaveAsync(_porta.Id, new SaveSavingsGoalRequest(300m), _userId));
    }

    [Fact]
    public async Task SaveAsync_ThrowsNotFound_WhenTheAccountIsNotTheUsers()
    {
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.SaveAsync(Guid.NewGuid(), new SaveSavingsGoalRequest(300m), _userId));
    }

    [Fact]
    public async Task DeleteAsync_RemovesOnlyTheGoal_AndReturnsFalseWithoutOne()
    {
        var goal = new SavingsGoal { AccountId = _porta.Id, TargetAmount = 100m };
        _repository.GetByAccountIdAsync(_porta.Id, _userId).Returns(goal);
        _repository.SaveChangesAsync().Returns(true);

        Assert.True(await _service.DeleteAsync(_porta.Id, _userId));
        _repository.Received(1).Remove(goal);
        Assert.False(await _service.DeleteAsync(Guid.NewGuid(), _userId));
    }
}
