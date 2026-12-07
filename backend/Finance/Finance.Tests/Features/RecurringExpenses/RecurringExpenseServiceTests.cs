using Finance.Entities;
using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Features.Categories;
using Finance.Features.Expenses;
using Finance.Features.RecurringExpenses;
using Finance.Shared;
using Finance.Tests.Features.RecurringIncomes;
using NSubstitute;

namespace Finance.Tests.Features.RecurringExpenses;

public class RecurringExpenseServiceTests
{
    private readonly IRecurringExpenseRepository _repository = Substitute.For<IRecurringExpenseRepository>();
    private readonly IAccountRepository _accountRepository = Substitute.For<IAccountRepository>();
    private readonly ICategoryRepository _categoryRepository = Substitute.For<ICategoryRepository>();
    private readonly IExpenseRepository _expenseRepository = Substitute.For<IExpenseRepository>();
    private readonly FixedTimeProvider _clock = new(new DateTime(2027, 3, 10, 12, 0, 0));
    private readonly RecurringExpenseService _service;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Account _account;
    private readonly Category _expenseCategory;
    private readonly Category _incomeCategory;

    public RecurringExpenseServiceTests()
    {
        _service = NewService(_clock);

        _account = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Nubank", Type = AccountType.Bank };
        _accountRepository.GetByIdAsync(_account.Id, _userId).Returns(_account);

        _expenseCategory = new Category { Id = Guid.NewGuid(), UserId = _userId, Name = "Assinaturas", Type = CategoryType.Expense };
        _incomeCategory = new Category { Id = Guid.NewGuid(), UserId = _userId, Name = "Aluguel", Type = CategoryType.Income };
        _categoryRepository.GetByIdAsync(_expenseCategory.Id, _userId).Returns(_expenseCategory);
        _categoryRepository.GetByIdAsync(_incomeCategory.Id, _userId).Returns(_incomeCategory);
    }

    private RecurringExpenseService NewService(TimeProvider clock) => new(
        _repository, _accountRepository, _categoryRepository, _expenseRepository, clock);

    private SaveRecurringExpenseRequest Save(decimal amount = 21.90m) =>
        new(" Spotify ", amount, 15, _account.Id, new DateOnly(2027, 1, 20), _expenseCategory.Id);

    [Fact]
    public async Task CreateAsync_NormalizesMonthsToTheFirstDay_AndTrimsTheDescription()
    {
        var request = Save() with { EndMonth = new DateOnly(2027, 12, 15) };

        var result = await _service.CreateAsync(request, _userId);

        Assert.Equal("Spotify", result.Description);
        Assert.Equal(new DateOnly(2027, 1, 1), result.StartMonth);
        Assert.Equal(new DateOnly(2027, 12, 1), result.EndMonth);
        Assert.Null(result.LastGeneratedMonth);
        Assert.True(result.IsActive);
        _repository.Received(1).Add(Arg.Is<RecurringExpense>(r =>
            r.UserId == _userId && r.Amount == 21.90m && r.DayOfMonth == 15 && r.CategoryId == _expenseCategory.Id));
        await _repository.Received(1).SaveChangesAsync();
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenTheEndIsBeforeTheStart()
    {
        var request = Save() with { EndMonth = new DateOnly(2026, 12, 31) };

        var ex = await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));

        Assert.Equal("End month cannot be earlier than start month.", ex.Message);
    }

    [Fact]
    public async Task CreateAsync_AcceptsTheEndInTheStartMonth()
    {
        var request = Save() with { EndMonth = new DateOnly(2027, 1, 5) };

        var result = await _service.CreateAsync(request, _userId);

        Assert.Equal(result.StartMonth, result.EndMonth);
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenTheAccountIsNotTheUsers()
    {
        var request = Save() with { AccountId = Guid.NewGuid() };

        var ex = await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));

        Assert.Equal("Account not found.", ex.Message);
        _repository.DidNotReceive().Add(Arg.Any<RecurringExpense>());
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenTheCategoryIsOfTypeIncome()
    {
        var request = Save() with { CategoryId = _incomeCategory.Id };

        var ex = await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));

        Assert.Equal("Category must be of type Expense.", ex.Message);
    }

    [Fact]
    public async Task CreateAsync_AcceptsNoCategory()
    {
        var result = await _service.CreateAsync(Save() with { CategoryId = null }, _userId);

        Assert.Null(result.CategoryId);
    }

    [Fact]
    public async Task UpdateByIdAsync_ThrowsNotFound_WhenItDoesNotExist()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.UpdateByIdAsync(Guid.NewGuid(), Save(), _userId));
    }

    [Fact]
    public async Task UpdateByIdAsync_ChangesOnlyTheMonthsStillToGenerate()
    {
        var recurring = Existing(new DateOnly(2027, 1, 1), lastGenerated: new DateOnly(2027, 2, 1));
        _repository.GetByIdAsync(recurring.Id, _userId).Returns(recurring);

        var result = await _service.UpdateByIdAsync(recurring.Id, Save(amount: 23.90m), _userId);
        var generated = await _service.GenerateAsync(_userId);

        // The months already generated keep their expenses; the next one comes with the new amount
        Assert.Equal(new DateOnly(2027, 2, 1), result.LastGeneratedMonth);
        Assert.NotNull(recurring.UpdatedAt);
        var item = Assert.Single(generated.Items);
        Assert.Equal((2027, 3, 23.90m), (item.Year, item.Month, item.Amount));
        _expenseRepository.Received(1).Add(Arg.Is<Expense>(e => e.Amount == 23.90m && e.Date == new DateOnly(2027, 3, 15)));
    }

    [Fact]
    public async Task DeleteByIdAsync_ReturnsFalse_WhenItDoesNotExist()
    {
        var result = await _service.DeleteByIdAsync(Guid.NewGuid(), _userId);

        Assert.False(result);
        _repository.DidNotReceive().Remove(Arg.Any<RecurringExpense>());
    }

    [Fact]
    public async Task DeleteByIdAsync_RemovesTheRecurringExpense()
    {
        var recurring = Existing(new DateOnly(2027, 1, 1));
        _repository.GetByIdAsync(recurring.Id, _userId).Returns(recurring);
        _repository.SaveChangesAsync().Returns(true);

        var result = await _service.DeleteByIdAsync(recurring.Id, _userId);

        Assert.True(result);
        _repository.Received(1).Remove(recurring);
    }

    private RecurringExpense Existing(DateOnly start, DateOnly? lastGenerated = null, DateOnly? end = null, int day = 31)
    {
        var recurring = new RecurringExpense
        {
            Id = Guid.NewGuid(), UserId = _userId, Description = "Academia", Amount = 99.90m, DayOfMonth = day,
            AccountId = _account.Id, CategoryId = _expenseCategory.Id, StartMonth = start, EndMonth = end,
            LastGeneratedMonth = lastGenerated
        };
        _repository.GetPendingAsync(_userId, Arg.Any<DateOnly>()).Returns(new List<RecurringExpense> { recurring });
        return recurring;
    }

    [Fact]
    public async Task GenerateAsync_CatchesUpEveryMonth_OnTheLastDayWhenTheMonthIsShorter()
    {
        var recurring = Existing(new DateOnly(2027, 1, 1));

        var result = await _service.GenerateAsync(_userId);

        Assert.Equal(3, result.ExpensesCreated);
        _expenseRepository.Received(1).Add(Arg.Is<Expense>(e => e.Date == new DateOnly(2027, 1, 31)));
        _expenseRepository.Received(1).Add(Arg.Is<Expense>(e => e.Date == new DateOnly(2027, 2, 28)));
        _expenseRepository.Received(1).Add(Arg.Is<Expense>(e =>
            e.Date == new DateOnly(2027, 3, 31) && e.UserId == _userId && e.Amount == 99.90m
            && e.AccountId == _account.Id && e.CategoryId == _expenseCategory.Id && e.Description == "Academia"
            && e.RecurringExpenseId == recurring.Id && e.InstallmentId == null));
        Assert.Equal(new DateOnly(2027, 3, 1), recurring.LastGeneratedMonth);
        await _repository.Received(1).SaveChangesAsync();
    }

    [Fact]
    public async Task GenerateAsync_RunsInATransactionHoldingTheUserLock()
    {
        Existing(new DateOnly(2027, 3, 1));
        var transaction = Substitute.For<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction>();
        _repository.BeginGenerationAsync(_userId).Returns(transaction);

        await _service.GenerateAsync(_userId);

        Received.InOrder(() =>
        {
            _repository.BeginGenerationAsync(_userId);
            _repository.GetPendingAsync(_userId, new DateOnly(2027, 3, 1));
            _repository.SaveChangesAsync();
            transaction.CommitAsync(Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task GenerateAsync_StartsAfterTheLastGeneratedMonth()
    {
        var recurring = Existing(new DateOnly(2027, 1, 1), lastGenerated: new DateOnly(2027, 2, 1));

        var result = await _service.GenerateAsync(_userId);

        var item = Assert.Single(result.Items);
        Assert.Equal((2027, 3), (item.Year, item.Month));
        Assert.Equal(recurring.Id, item.RecurringExpenseId);
        _expenseRepository.Received(1).Add(Arg.Any<Expense>());
        Assert.Equal(new DateOnly(2027, 3, 1), recurring.LastGeneratedMonth);
    }

    [Fact]
    public async Task GenerateAsync_CalledAgain_CreatesNothing()
    {
        Existing(new DateOnly(2027, 2, 1));

        var first = await _service.GenerateAsync(_userId);
        var second = await _service.GenerateAsync(_userId);

        Assert.Equal(2, first.ExpensesCreated);
        Assert.Equal(0, second.ExpensesCreated);
        Assert.Empty(second.Items);
        _expenseRepository.Received(2).Add(Arg.Any<Expense>());
    }

    [Fact]
    public async Task GenerateAsync_StopsAtTheEndMonth()
    {
        var recurring = Existing(new DateOnly(2026, 11, 1), end: new DateOnly(2027, 1, 1), day: 10);

        var result = await _service.GenerateAsync(_userId);

        Assert.Equal(3, result.ExpensesCreated);
        _expenseRepository.DidNotReceive().Add(Arg.Is<Expense>(e => e.Date > new DateOnly(2027, 1, 31)));
        Assert.Equal(new DateOnly(2027, 1, 1), recurring.LastGeneratedMonth);
    }

    [Fact]
    public async Task GenerateAsync_CreatesNothing_BeforeTheStartMonth()
    {
        var recurring = Existing(new DateOnly(2027, 5, 1));

        var result = await _service.GenerateAsync(_userId);

        Assert.Equal(0, result.ExpensesCreated);
        _expenseRepository.DidNotReceive().Add(Arg.Any<Expense>());
        Assert.Null(recurring.LastGeneratedMonth);
    }

    [Fact]
    public async Task GenerateAsync_UsesBrasiliaTime_ForTheCurrentMonth()
    {
        // 1 April 01:00 UTC is still 31 March 22:00 in Brasília
        var service = NewService(new FixedTimeProvider(new DateTime(2027, 4, 1, 1, 0, 0)));
        var recurring = Existing(new DateOnly(2027, 3, 1));

        await service.GenerateAsync(_userId);

        await _repository.Received(1).GetPendingAsync(_userId, new DateOnly(2027, 3, 1));
        _expenseRepository.Received(1).Add(Arg.Any<Expense>());
        Assert.Equal(new DateOnly(2027, 3, 1), recurring.LastGeneratedMonth);
    }

    [Fact]
    public async Task GetAllAsync_MarksAsInactive_WhenTheEndMonthHasPassed()
    {
        var ended = new RecurringExpense
        {
            Id = Guid.NewGuid(), UserId = _userId, Description = "Faculdade", Amount = 900m, DayOfMonth = 5,
            AccountId = _account.Id, StartMonth = new DateOnly(2026, 1, 1), EndMonth = new DateOnly(2027, 2, 1)
        };
        var running = new RecurringExpense
        {
            Id = Guid.NewGuid(), UserId = _userId, Description = "Vivo", Amount = 60m, DayOfMonth = 10,
            AccountId = _account.Id, StartMonth = new DateOnly(2026, 1, 1), EndMonth = new DateOnly(2027, 3, 1)
        };
        _repository.GetAllByUserIdAsync(_userId).Returns(new List<RecurringExpense> { ended, running });

        var result = await _service.GetAllAsync(_userId);

        Assert.False(result[0].IsActive);
        Assert.True(result[1].IsActive); // ends this month: still running
    }
}
