using Finance.DTOs.Expense;
using Finance.Entities;
using Finance.Exceptions;
using Finance.Interfaces;
using Finance.Services;
using NSubstitute;

namespace Finance.Tests.Services;

public class ExpenseServiceTests
{
    private readonly IExpenseRepository _expenseRepository = Substitute.For<IExpenseRepository>();
    private readonly IAccountRepository _accountRepository = Substitute.For<IAccountRepository>();
    private readonly ExpenseService _service;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Account _account;

    public ExpenseServiceTests()
    {
        _service = new ExpenseService(_expenseRepository, _accountRepository);
        _account = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Nubank" };
        _accountRepository.GetByIdAsync(_account.Id, _userId).Returns(_account);
    }

    [Fact]
    public async Task CreateAsync_ReturnsNull_WhenAccountDoesNotBelongToTheUser()
    {
        var otherAccountId = Guid.NewGuid();
        _accountRepository.GetByIdAsync(otherAccountId, _userId).Returns((Account?)null);
        var request = new CreateExpenseRequest(otherAccountId, 50m, new DateOnly(2026, 6, 1), "Mercado");

        var result = await _service.CreateAsync(request, _userId);

        Assert.Null(result);
        _expenseRepository.DidNotReceive().Add(Arg.Any<Expense>());
    }

    [Fact]
    public async Task CreateAsync_AddsExpenseToTheAccount()
    {
        var request = new CreateExpenseRequest(_account.Id, 50m, new DateOnly(2026, 6, 1), "Mercado");

        var result = await _service.CreateAsync(request, _userId);

        Assert.NotNull(result);
        Assert.Equal(_account.Id, result.AccountId);
        Assert.Equal(50m, result.Amount);
        _expenseRepository.Received(1).Add(Arg.Is<Expense>(e => e.UserId == _userId && e.AccountId == _account.Id));
    }

    [Fact]
    public async Task UpdateByIdAsync_ThrowsNotFound_WhenExpenseDoesNotExist()
    {
        var id = Guid.NewGuid();
        _expenseRepository.GetByIdAsync(id, _userId).Returns((Expense?)null);
        var request = new UpdateExpenseRequest(_account.Id, 10m, new DateOnly(2026, 6, 1), "Mercado");

        await Assert.ThrowsAsync<NotFoundException>(() => _service.UpdateByIdAsync(id, request, _userId));
    }

    [Fact]
    public async Task UpdateByIdAsync_Throws_WhenNewAccountDoesNotBelongToTheUser()
    {
        var expense = NewExpense();
        var otherAccountId = Guid.NewGuid();
        _accountRepository.GetByIdAsync(otherAccountId, _userId).Returns((Account?)null);
        var request = new UpdateExpenseRequest(otherAccountId, 10m, new DateOnly(2026, 6, 1), "Mercado");

        await Assert.ThrowsAsync<ArgumentException>(() => _service.UpdateByIdAsync(expense.Id, request, _userId));

        Assert.Equal(_account.Id, expense.AccountId);
    }

    [Fact]
    public async Task UpdateByIdAsync_UpdatesFields_WhenAccountIsUnchanged()
    {
        var expense = NewExpense();
        var request = new UpdateExpenseRequest(_account.Id, 75.5m, new DateOnly(2026, 7, 10), "Farmácia");

        var result = await _service.UpdateByIdAsync(expense.Id, request, _userId);

        Assert.Equal(75.5m, result.Amount);
        Assert.Equal("Farmácia", expense.Description);
        Assert.Equal(new DateOnly(2026, 7, 10), expense.DateSpent);
        Assert.NotNull(expense.UpdatedAt);
        // Same account: no need to check ownership again
        await _accountRepository.DidNotReceive().GetByIdAsync(_account.Id, _userId);
    }

    [Fact]
    public async Task DeleteByIdAsync_ReturnsFalse_WhenExpenseNotFound()
    {
        var id = Guid.NewGuid();
        _expenseRepository.GetByIdAsync(id, _userId).Returns((Expense?)null);

        var result = await _service.DeleteByIdAsync(id, _userId);

        Assert.False(result);
        _expenseRepository.DidNotReceive().Remove(Arg.Any<Expense>());
    }

    private Expense NewExpense()
    {
        var expense = new Expense
        {
            Id = Guid.NewGuid(), UserId = _userId, AccountId = _account.Id,
            Amount = 20m, DateSpent = new DateOnly(2026, 6, 1), Description = "Mercado"
        };
        _expenseRepository.GetByIdAsync(expense.Id, _userId).Returns(expense);
        return expense;
    }
}
