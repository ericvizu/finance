using Finance.Entities;
using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Features.Categories;
using Finance.Features.Incomes;
using Finance.Features.Payslips;
using Finance.Features.RecurringIncomes;
using Finance.Features.Salaries;
using Finance.Shared;
using NSubstitute;

namespace Finance.Tests.Features.RecurringIncomes;

public class RecurringIncomeServiceTests
{
    private readonly IRecurringIncomeRepository _repository = Substitute.For<IRecurringIncomeRepository>();
    private readonly IAccountRepository _accountRepository = Substitute.For<IAccountRepository>();
    private readonly ICategoryRepository _categoryRepository = Substitute.For<ICategoryRepository>();
    private readonly ISalaryRepository _salaryRepository = Substitute.For<ISalaryRepository>();
    private readonly IIncomeRepository _incomeRepository = Substitute.For<IIncomeRepository>();
    private readonly IPayslipRepository _payslipRepository = Substitute.For<IPayslipRepository>();
    private readonly IPayslipService _payslipService = Substitute.For<IPayslipService>();
    private readonly FixedTimeProvider _clock = new(new DateTime(2027, 3, 10, 12, 0, 0));
    private readonly RecurringIncomeService _service;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Account _account;
    private readonly Account _person;
    private readonly Category _incomeCategory;
    private readonly Category _expenseCategory;
    private readonly Salary _salary;

    public RecurringIncomeServiceTests()
    {
        _service = NewService(_clock);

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

    private RecurringIncomeService NewService(TimeProvider clock) => new(
        _repository, _accountRepository, _categoryRepository, _salaryRepository,
        _incomeRepository, _payslipRepository, _payslipService, clock);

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

    private RecurringIncome Plain(DateOnly start, DateOnly? lastGenerated = null, DateOnly? end = null, int day = 31)
    {
        var recurring = new RecurringIncome
        {
            Id = Guid.NewGuid(), UserId = _userId, Description = "Aluguel do quarto", Amount = 800m, DayOfMonth = day,
            AccountId = _account.Id, CategoryId = _incomeCategory.Id, StartMonth = start, EndMonth = end,
            LastGeneratedMonth = lastGenerated
        };
        _repository.GetPendingAsync(_userId, Arg.Any<DateOnly>()).Returns(new List<RecurringIncome> { recurring });
        return recurring;
    }

    private RecurringIncome FromSalary(DateOnly start)
    {
        var recurring = new RecurringIncome
        {
            Id = Guid.NewGuid(), UserId = _userId, Description = "Salário", DayOfMonth = 5,
            AccountId = _account.Id, CategoryId = _incomeCategory.Id, SalaryId = _salary.Id, Salary = _salary,
            StartMonth = start
        };
        _repository.GetPendingAsync(_userId, Arg.Any<DateOnly>()).Returns(new List<RecurringIncome> { recurring });
        return recurring;
    }

    // A draft whose previous payslip was paid on the 7th of the following month
    private void Draft(int year, int month)
    {
        var payDate = new DateOnly(year, month, 1).AddMonths(1).AddDays(6);
        _payslipService.GetDraftAsync(_salary.Id, year, month, _userId).Returns(new PayslipDraftResponse(
            _salary.Id, year, month, payDate, _account.Id, _incomeCategory.Id, 5000m, 4500m,
            [new PayslipDraftItemResponse(PayslipItemType.Deduction, "INSS", 500m, null, null)]));
    }

    private static PayslipResponse Payslip(CreatePayslipRequest r) => new(
        Guid.NewGuid(), r.SalaryId!.Value, "Empresa", r.Year!.Value, r.Month!.Value, r.PayDate!.Value,
        r.AccountId!.Value, r.CategoryId, r.GrossAmount!.Value, 0m, 500m, 4500m, Guid.NewGuid(), DateTime.UtcNow, []);

    [Fact]
    public async Task GenerateAsync_CatchesUpEveryMonth_OnTheLastDayWhenTheMonthIsShorter()
    {
        var recurring = Plain(new DateOnly(2027, 1, 1));

        var result = await _service.GenerateAsync(_userId);

        Assert.Equal(3, result.IncomesCreated);
        Assert.Equal(0, result.PayslipsCreated);
        _incomeRepository.Received(1).Add(Arg.Is<Income>(i => i.Date == new DateOnly(2027, 1, 31)));
        _incomeRepository.Received(1).Add(Arg.Is<Income>(i => i.Date == new DateOnly(2027, 2, 28)));
        _incomeRepository.Received(1).Add(Arg.Is<Income>(i =>
            i.Date == new DateOnly(2027, 3, 31) && i.Amount == 800m && i.RecurringIncomeId == recurring.Id &&
            i.AccountId == _account.Id && i.CategoryId == _incomeCategory.Id && i.UserId == _userId));
        Assert.Equal(new DateOnly(2027, 3, 1), recurring.LastGeneratedMonth);
        await _repository.Received(1).SaveChangesAsync();
    }

    [Fact]
    public async Task GenerateAsync_RunsInATransactionHoldingTheUserLock()
    {
        Plain(new DateOnly(2027, 3, 1));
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
        var recurring = Plain(new DateOnly(2027, 1, 1), lastGenerated: new DateOnly(2027, 2, 1));

        var result = await _service.GenerateAsync(_userId);

        var item = Assert.Single(result.Items);
        Assert.Equal((2027, 3), (item.Year, item.Month));
        _incomeRepository.Received(1).Add(Arg.Any<Income>());
        Assert.Equal(new DateOnly(2027, 3, 1), recurring.LastGeneratedMonth);
    }

    [Fact]
    public async Task GenerateAsync_StopsAtTheEndMonth()
    {
        var recurring = Plain(new DateOnly(2026, 11, 1), end: new DateOnly(2027, 1, 1), day: 10);

        var result = await _service.GenerateAsync(_userId);

        Assert.Equal(3, result.IncomesCreated);
        _incomeRepository.DidNotReceive().Add(Arg.Is<Income>(i => i.Date > new DateOnly(2027, 1, 31)));
        Assert.Equal(new DateOnly(2027, 1, 1), recurring.LastGeneratedMonth);
    }

    [Fact]
    public async Task GenerateAsync_UsesBrasiliaTime_ForTheCurrentMonth()
    {
        // 1 April 01:00 UTC is still 31 March 22:00 in Brasília
        var service = NewService(new FixedTimeProvider(new DateTime(2027, 4, 1, 1, 0, 0)));
        var recurring = Plain(new DateOnly(2027, 3, 1));

        await service.GenerateAsync(_userId);

        await _repository.Received(1).GetPendingAsync(_userId, new DateOnly(2027, 3, 1));
        _incomeRepository.Received(1).Add(Arg.Any<Income>());
        Assert.Equal(new DateOnly(2027, 3, 1), recurring.LastGeneratedMonth);
    }

    [Fact]
    public async Task GenerateAsync_CreatesThePayslipFromTheDraft_WhenLinkedToASalary()
    {
        var recurring = FromSalary(new DateOnly(2027, 3, 1));
        Draft(2027, 3);
        _payslipService.CreateAsync(Arg.Any<CreatePayslipRequest>(), _userId)
            .Returns(call => Payslip(call.Arg<CreatePayslipRequest>()));

        var result = await _service.GenerateAsync(_userId);

        Assert.Equal(1, result.PayslipsCreated);
        Assert.Equal(0, result.IncomesCreated);
        Assert.Equal(4500m, Assert.Single(result.Items).Amount);
        // Paid on the recurring income's day, in the following month like the previous payslip
        await _payslipService.Received(1).CreateAsync(Arg.Is<CreatePayslipRequest>(r =>
            r.SalaryId == _salary.Id && r.Year == 2027 && r.Month == 3 && r.PayDate == new DateOnly(2027, 4, 5) &&
            r.AccountId == _account.Id && r.CategoryId == _incomeCategory.Id && r.GrossAmount == 5000m &&
            r.Items!.Count == 1 && r.Items[0].Type == PayslipItemType.Deduction && r.Items[0].Amount == 500m), _userId);
        _incomeRepository.DidNotReceive().Add(Arg.Any<Income>());
        Assert.Equal(new DateOnly(2027, 3, 1), recurring.LastGeneratedMonth);
    }

    [Fact]
    public async Task GenerateAsync_FirstPayslip_IsPaidInItsOwnMonth_WithTheSalaryDeductions()
    {
        FromSalary(new DateOnly(2027, 3, 1));
        _payslipService.GetDraftAsync(_salary.Id, 2027, 3, _userId).Returns(new PayslipDraftResponse(
            _salary.Id, 2027, 3, new DateOnly(2027, 3, 31), null, null, 5000m, 5000m, []));
        _payslipService.CreateAsync(Arg.Any<CreatePayslipRequest>(), _userId)
            .Returns(call => Payslip(call.Arg<CreatePayslipRequest>()));

        await _service.GenerateAsync(_userId);

        await _payslipService.Received(1).CreateAsync(
            Arg.Is<CreatePayslipRequest>(r => r.PayDate == new DateOnly(2027, 3, 5) &&
                r.Items!.Count == 1 && r.Items[0].Type == PayslipItemType.Deduction &&
                r.Items[0].Description == "Descontos" && r.Items[0].Amount == 800m), _userId);
    }

    [Fact]
    public async Task GenerateAsync_SkipsMonthsWithAPayslipOrOutsideTheSalaryPeriod()
    {
        _salary.StartDate = new DateOnly(2027, 1, 15);
        var recurring = FromSalary(new DateOnly(2026, 12, 1));
        _payslipRepository.ExistsForMonthAsync(_salary.Id, 2027, 2).Returns(true);
        Draft(2027, 1);
        Draft(2027, 3);
        _payslipService.CreateAsync(Arg.Any<CreatePayslipRequest>(), _userId)
            .Returns(call => Payslip(call.Arg<CreatePayslipRequest>()));

        var result = await _service.GenerateAsync(_userId);

        // December is before the salary starts; February was typed by hand
        Assert.Equal([1, 3], result.Items.Select(i => i.Month));
        await _payslipService.DidNotReceive().GetDraftAsync(_salary.Id, 2026, 12, _userId);
        await _payslipService.DidNotReceive().GetDraftAsync(_salary.Id, 2027, 2, _userId);
        Assert.Equal(new DateOnly(2027, 3, 1), recurring.LastGeneratedMonth);
    }

    [Fact]
    public async Task GenerateAsync_SkipsAMonthWhoseDraftIsNotAValidPayslip()
    {
        var recurring = FromSalary(new DateOnly(2027, 3, 1));
        Draft(2027, 3);
        _payslipService.CreateAsync(Arg.Any<CreatePayslipRequest>(), _userId)
            .Returns(Task.FromException<PayslipResponse>(new ArgumentException("Net amount must be greater than zero.")));

        var result = await _service.GenerateAsync(_userId);

        Assert.Empty(result.Items);
        Assert.Equal(new DateOnly(2027, 3, 1), recurring.LastGeneratedMonth);
    }

    [Fact]
    public async Task DeleteByIdAsync_UsedByARecurringTransfer_Conflicts()
    {
        var recurring = new RecurringIncome { Id = Guid.NewGuid(), UserId = _userId, Description = "Salário" };
        _repository.GetByIdAsync(recurring.Id, _userId).Returns(recurring);
        _repository.IsUsedByRecurringTransferAsync(recurring.Id).Returns(true);

        await Assert.ThrowsAsync<ConflictException>(() => _service.DeleteByIdAsync(recurring.Id, _userId));
        _repository.DidNotReceive().Remove(Arg.Any<RecurringIncome>());
    }
}

// Clock fixed at a local date, for the month calculations
// A clock stopped at `utc`
internal sealed class FixedTimeProvider(DateTime utc) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => new(DateTime.SpecifyKind(utc, DateTimeKind.Utc));
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}
