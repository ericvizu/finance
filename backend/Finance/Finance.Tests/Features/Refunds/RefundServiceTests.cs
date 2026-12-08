using Finance.Entities;
using Finance.Features.Accounts;
using Finance.Features.Expenses;
using Finance.Features.Incomes;
using Finance.Features.Refunds;
using Finance.Shared;
using Finance.Tests.Features.RecurringIncomes;
using NSubstitute;

namespace Finance.Tests.Features.Refunds;

public class RefundServiceTests
{
    private readonly IExpenseRepository _expenseRepository = Substitute.For<IExpenseRepository>();
    private readonly IIncomeRepository _incomeRepository = Substitute.For<IIncomeRepository>();
    private readonly IAccountRepository _accountRepository = Substitute.For<IAccountRepository>();
    private readonly RefundService _service;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Account _account;
    private readonly Account _otherAccount;

    public RefundServiceTests()
    {
        // 2026-06-20 15:00 UTC = 12:00 in Brasília
        _service = new RefundService(_expenseRepository, _incomeRepository, _accountRepository,
            new FixedTimeProvider(new DateTime(2026, 6, 20, 15, 0, 0)));
        _account = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Nubank" };
        _otherAccount = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Itaú" };
        _accountRepository.GetByIdAsync(_account.Id, _userId).Returns(_account);
        _accountRepository.GetByIdAsync(_otherAccount.Id, _userId).Returns(_otherAccount);
        _incomeRepository.SaveChangesAsync().Returns(true);
    }

    private Expense NewExpense(decimal amount = 100m, params decimal[] refunds)
    {
        var expense = new Expense
        {
            Id = Guid.NewGuid(), UserId = _userId, AccountId = _account.Id,
            Amount = amount, Date = new DateOnly(2026, 6, 10), Description = "Tênis"
        };
        foreach (var r in refunds)
        {
            var refund = new Income
            {
                Id = Guid.NewGuid(), UserId = _userId, AccountId = _account.Id, Amount = r,
                Date = new DateOnly(2026, 6, 12), Description = "Estorno: Tênis",
                RefundOfExpenseId = expense.Id, RefundOfExpense = expense
            };
            expense.Refunds.Add(refund);
            _incomeRepository.GetRefundByIdAsync(refund.Id, _userId).Returns(refund);
        }
        _expenseRepository.GetByIdAsync(expense.Id, _userId).Returns(expense);
        return expense;
    }

    [Fact]
    public async Task CreateAsync_RefundsWhatIsLeft_TodayInTheExpenseAccount_ByDefault()
    {
        var expense = NewExpense(100m, 30m);

        var result = await _service.CreateAsync(new CreateRefundRequest(expense.Id), _userId);

        _incomeRepository.Received(1).Add(Arg.Is<Income>(i =>
            i.Amount == 70m && i.RefundOfExpenseId == expense.Id && i.CategoryId == null && i.UserId == _userId));
        Assert.Equal(70m, result.Amount);
        Assert.Equal(new DateOnly(2026, 6, 20), result.Date);
        Assert.Equal(_account.Id, result.AccountId);
        Assert.Equal("Estorno: Tênis", result.Description);
        Assert.Equal(0m, result.Remaining);
    }

    [Fact]
    public async Task CreateAsync_UsesTheInformedFields()
    {
        var expense = NewExpense();
        var request = new CreateRefundRequest(expense.Id, 40m, new DateOnly(2026, 6, 15), _otherAccount.Id, " Reembolso Unimed ");

        var result = await _service.CreateAsync(request, _userId);

        Assert.Equal(40m, result.Amount);
        Assert.Equal(new DateOnly(2026, 6, 15), result.Date);
        Assert.Equal(_otherAccount.Id, result.AccountId);
        Assert.Equal("Reembolso Unimed", result.Description);
        Assert.Equal(60m, result.Remaining);
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenTheRefundIsMoreThanWhatIsLeft()
    {
        var expense = NewExpense(100m, 30m);

        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.CreateAsync(new CreateRefundRequest(expense.Id, 70.01m), _userId));

        Assert.Contains("70.00", ex.Message);
        _incomeRepository.DidNotReceive().Add(Arg.Any<Income>());
    }

    [Fact]
    public async Task CreateAsync_Conflicts_WhenTheExpenseWasAlreadyFullyRefunded()
    {
        var expense = NewExpense(100m, 60m, 40m);

        await Assert.ThrowsAsync<ConflictException>(() => _service.CreateAsync(new CreateRefundRequest(expense.Id), _userId));
    }

    [Fact]
    public async Task CreateAsync_Conflicts_WhenTheExpenseIsAnInstallment()
    {
        var expense = NewExpense();
        expense.InstallmentId = Guid.NewGuid();

        await Assert.ThrowsAsync<ConflictException>(() => _service.CreateAsync(new CreateRefundRequest(expense.Id), _userId));
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenDatedBeforeTheExpense()
    {
        var expense = NewExpense();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.CreateAsync(new CreateRefundRequest(expense.Id, Date: new DateOnly(2026, 6, 9)), _userId));
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenTheExpenseOrTheAccountIsNotTheUsers()
    {
        var expense = NewExpense();
        var unknown = Guid.NewGuid();

        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(new CreateRefundRequest(unknown), _userId));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.CreateAsync(new CreateRefundRequest(expense.Id, AccountId: unknown), _userId));
        _incomeRepository.DidNotReceive().Add(Arg.Any<Income>());
    }

    [Fact]
    public async Task UpdateAsync_DoesNotCountTheRefundBeingChanged()
    {
        var expense = NewExpense(100m, 30m, 50m);
        var refund = expense.Refunds.Last();

        var result = await _service.UpdateAsync(refund.Id,
            new UpdateRefundRequest(70m, new DateOnly(2026, 6, 18), _account.Id), _userId);

        Assert.Equal(70m, refund.Amount);
        Assert.Equal(0m, result.Remaining);
        await Assert.ThrowsAsync<ArgumentException>(() => _service.UpdateAsync(refund.Id,
            new UpdateRefundRequest(70.5m, new DateOnly(2026, 6, 18), _account.Id), _userId));
    }

    [Fact]
    public async Task UpdateAsync_ThrowsNotFound_WhenTheRefundDoesNotExist()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.UpdateAsync(Guid.NewGuid(),
            new UpdateRefundRequest(10m, new DateOnly(2026, 6, 18), _account.Id), _userId));
    }

    [Fact]
    public async Task DeleteAsync_RemovesTheRefund_AndReturnsFalseWhenNotFound()
    {
        var expense = NewExpense(100m, 30m);
        var refund = expense.Refunds.Single();

        Assert.True(await _service.DeleteAsync(refund.Id, _userId));
        _incomeRepository.Received(1).Remove(refund);
        Assert.False(await _service.DeleteAsync(Guid.NewGuid(), _userId));
    }

    [Fact]
    public async Task GetByExpenseAsync_ListsTheRefunds_OrNullWhenTheExpenseDoesNotExist()
    {
        var expense = NewExpense(100m, 30m, 20m);

        var result = await _service.GetByExpenseAsync(expense.Id, _userId);

        Assert.Equal(2, result!.Count);
        Assert.All(result, r => Assert.Equal(50m, r.Remaining));
        Assert.Null(await _service.GetByExpenseAsync(Guid.NewGuid(), _userId));
    }
}
