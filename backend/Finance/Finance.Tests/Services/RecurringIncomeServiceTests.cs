using Finance.DTOs.RecurringIncome;
using Finance.Entities;
using Finance.Enums;
using Finance.Exceptions;
using Finance.Interfaces;
using Finance.Services;
using NSubstitute;

namespace Finance.Tests.Services;

public class RecurringIncomeServiceTests
{
    private readonly IRecurringIncomeRepository _repository = Substitute.For<IRecurringIncomeRepository>();
    private readonly IAccountRepository _accountRepository = Substitute.For<IAccountRepository>();
    private readonly ICategoryRepository _categoryRepository = Substitute.For<ICategoryRepository>();
    private readonly ISalaryRepository _salaryRepository = Substitute.For<ISalaryRepository>();
    private readonly FixedTimeProvider _clock = new(new DateTime(2027, 3, 10));
    private readonly RecurringIncomeService _service;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Account _account;
    private readonly Account _person;
    private readonly Category _incomeCategory;
    private readonly Category _expenseCategory;
    private readonly Salary _salary;

    public RecurringIncomeServiceTests()
    {
        _service = new RecurringIncomeService(
            _repository, _accountRepository, _categoryRepository, _salaryRepository, _clock);

        _account = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Nubank", Type = AccountType.Bank };
        _person = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Mãe", Type = AccountType.Person };
        _accountRepository.GetByIdAsync(_account.Id, _userId).Returns(_account);
        _accountRepository.GetByIdAsync(_person.Id, _userId).Returns(_person);

        _incomeCategory = new Category { Id = Guid.NewGuid(), UserId = _userId, Name = "Aluguel", Type = CategoryType.Income };
        _expenseCategory = new Category { Id = Guid.NewGuid(), UserId = _userId, Name = "Mercado", Type = CategoryType.Expense };
        _categoryRepository.GetByIdAsync(_incomeCategory.Id, _userId).Returns(_incomeCategory);
        _categoryRepository.GetByIdAsync(_expenseCategory.Id, _userId).Returns(_expenseCategory);

        _salary = new Salary
        {
            Id = Guid.NewGuid(), UserId = _userId, Name = "Empresa", GrossAmount = 5000m, NetAmount = 4200m,
            StartDate = new DateOnly(2026, 1, 1)
        };
        _salaryRepository.GetByIdAsync(_salary.Id, _userId).Returns(_salary);
    }

    private CreateRecurringIncomeRequest Create(decimal? amount = 800m, Guid? salaryId = null) =>
        new("Aluguel do quarto", 10, _account.Id, new DateOnly(2027, 1, 20), amount, _incomeCategory.Id, salaryId);

    [Fact]
    public async Task CreateAsync_NormalizesMonthsToTheFirstDay()
    {
        var request = Create() with { EndMonth = new DateOnly(2027, 12, 15) };

        var result = await _service.CreateAsync(request, _userId);

        Assert.Equal(new DateOnly(2027, 1, 1), result.StartMonth);
        Assert.Equal(new DateOnly(2027, 12, 1), result.EndMonth);
        Assert.Equal(800m, result.EstimatedAmount);
        Assert.True(result.IsActive);
        _repository.Received(1).Add(Arg.Is<RecurringIncome>(r => r.UserId == _userId && r.DayOfMonth == 10));
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenAmountIsMissingWithoutSalary()
    {
        var ex = await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(Create(amount: null), _userId));

        Assert.Contains("Amount is mandatory", ex.Message);
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenSalaryHasAnAmount()
    {
        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.CreateAsync(Create(amount: 100m, salaryId: _salary.Id), _userId));

        Assert.Contains("payslip", ex.Message);
    }

    [Fact]
    public async Task CreateAsync_UsesTheSalaryNetAsEstimate()
    {
        var result = await _service.CreateAsync(Create(amount: null, salaryId: _salary.Id), _userId);

        Assert.Null(result.Amount);
        Assert.Equal(4200m, result.EstimatedAmount);
        Assert.Equal("Empresa", result.SalaryName);
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenSalaryAlreadyHasARecurringIncome()
    {
        _repository.ExistsForSalaryAsync(_salary.Id, null).Returns(true);

        await Assert.ThrowsAsync<ConflictException>(() =>
            _service.CreateAsync(Create(amount: null, salaryId: _salary.Id), _userId));
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenSalaryGoesToAPersonAccount()
    {
        var request = Create(amount: null, salaryId: _salary.Id) with { AccountId = _person.Id };

        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenCategoryIsOfTypeExpense()
    {
        var request = Create() with { CategoryId = _expenseCategory.Id };

        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenEndIsBeforeStart()
    {
        var request = Create() with { EndMonth = new DateOnly(2026, 12, 31) };

        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));
    }

    [Fact]
    public async Task UpdateByIdAsync_KeepsTheLastGeneratedMonth()
    {
        var recurring = new RecurringIncome
        {
            Id = Guid.NewGuid(), UserId = _userId, Description = "Aluguel", Amount = 800m, DayOfMonth = 10,
            AccountId = _account.Id, StartMonth = new DateOnly(2027, 1, 1), LastGeneratedMonth = new DateOnly(2027, 3, 1)
        };
        _repository.GetByIdAsync(recurring.Id, _userId).Returns(recurring);
        var request = new UpdateRecurringIncomeRequest("Aluguel novo", 15, _account.Id, new DateOnly(2027, 1, 1), 900m,
            EndMonth: new DateOnly(2027, 2, 1));

        var result = await _service.UpdateByIdAsync(recurring.Id, request, _userId);

        Assert.Equal(900m, recurring.Amount);
        Assert.Equal(new DateOnly(2027, 3, 1), result.LastGeneratedMonth);
        Assert.False(result.IsActive); // ended in February, today is March
    }

    [Fact]
    public async Task UpdateByIdAsync_ThrowsNotFound_WhenItDoesNotExist()
    {
        var request = new UpdateRecurringIncomeRequest("Aluguel", 10, _account.Id, new DateOnly(2027, 1, 1), 800m);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.UpdateByIdAsync(Guid.NewGuid(), request, _userId));
    }
}

// Clock fixed at a local date, for the month calculations
internal sealed class FixedTimeProvider(DateTime local) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => new(DateTime.SpecifyKind(local, DateTimeKind.Utc));
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}
