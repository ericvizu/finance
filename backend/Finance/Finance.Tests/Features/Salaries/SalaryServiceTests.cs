using Finance.Entities;
using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Features.Categories;
using Finance.Features.RecurringIncomes;
using Finance.Features.Salaries;
using Finance.Shared;
using Finance.Tests.Features.RecurringIncomes;
using NSubstitute;

namespace Finance.Tests.Features.Salaries;

public class SalaryServiceTests
{
    private readonly ISalaryRepository _repository = Substitute.For<ISalaryRepository>();
    private readonly IRecurringIncomeRepository _recurringRepository = Substitute.For<IRecurringIncomeRepository>();
    private readonly IAccountRepository _accountRepository = Substitute.For<IAccountRepository>();
    private readonly ICategoryRepository _categoryRepository = Substitute.For<ICategoryRepository>();
    private readonly SalaryService _service;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Account _bank;
    private readonly Account _mae;
    private readonly Category _salario;

    public SalaryServiceTests()
    {
        // 08/12/2026 in Brasília: the current month is December
        _service = new SalaryService(_repository, _recurringRepository, _accountRepository, _categoryRepository,
            new FixedTimeProvider(new DateTime(2026, 12, 8, 15, 0, 0)));
        _bank = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Picpay", Type = AccountType.Bank };
        _mae = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Mãe", Type = AccountType.Person };
        _salario = new Category { Id = Guid.NewGuid(), UserId = _userId, Name = "Salário", Type = CategoryType.Income };
        _accountRepository.GetByIdAsync(_bank.Id, _userId).Returns(_bank);
        _accountRepository.GetByIdAsync(_mae.Id, _userId).Returns(_mae);
        _categoryRepository.GetByIdAsync(_salario.Id, _userId).Returns(_salario);
    }

    [Fact]
    public async Task CreateAsync_WithAccountAndPayDay_MakesTheRecurringIncomeThatGeneratesThePayslips()
    {
        RecurringIncome? added = null;
        _recurringRepository.Add(Arg.Do<RecurringIncome>(r => added = r));
        var request = new CreateSalaryRequest(
            "CLT", 5000m, 4000m, new DateOnly(2025, 3, 1), null, _bank.Id, 5, _salario.Id);

        var result = await _service.CreateAsync(request, _userId);

        Assert.NotNull(added);
        Assert.Equal((_userId, "CLT", (decimal?)null), (added.UserId, added.Description, added.Amount));
        Assert.Equal((_bank.Id, 5, (Guid?)_salario.Id), (added.AccountId, added.DayOfMonth, added.CategoryId));
        // From the current month on: the past months don't get payslips all at once
        Assert.Equal(new DateOnly(2026, 12, 1), added.StartMonth);
        Assert.Null(added.EndMonth);
        await _recurringRepository.Received(1).SaveChangesAsync();
        Assert.NotNull(result);
        Assert.Equal((_bank.Id, 5, _salario.Id), (result.AccountId!.Value, result.PayDay!.Value, result.CategoryId!.Value));
    }

    [Fact]
    public async Task CreateAsync_StartsTheRecurringIncome_WithASalaryThatStartsLater()
    {
        RecurringIncome? added = null;
        _recurringRepository.Add(Arg.Do<RecurringIncome>(r => added = r));
        var request = new CreateSalaryRequest(
            "Novo emprego", 5000m, 4000m, new DateOnly(2027, 2, 10), new DateOnly(2027, 8, 31), _bank.Id, 30);

        await _service.CreateAsync(request, _userId);

        Assert.NotNull(added);
        Assert.Equal((new DateOnly(2027, 2, 1), new DateOnly(2027, 8, 1)), (added.StartMonth, added.EndMonth!.Value));
    }

    [Fact]
    public async Task CreateAsync_WithoutAccountAndPayDay_MakesNoRecurringIncome()
    {
        var result = await _service.CreateAsync(
            new CreateSalaryRequest("Emprego", 2000m, 1500m, new DateOnly(2026, 1, 1), null), _userId);

        _recurringRepository.DidNotReceive().Add(Arg.Any<RecurringIncome>());
        Assert.Null(result!.PayDay);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task CreateAsync_Throws_WhenOnlyTheAccountOrOnlyThePayDayIsInformed(bool account, bool payDay)
    {
        var request = new CreateSalaryRequest(
            "Emprego", 2000m, 1500m, new DateOnly(2026, 1, 1), null, account ? _bank.Id : null, payDay ? 5 : null);

        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));

        _repository.DidNotReceive().Add(Arg.Any<Salary>());
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenTheNetGoesToAPersonAccount()
    {
        var request = new CreateSalaryRequest("Emprego", 2000m, 1500m, new DateOnly(2026, 1, 1), null, _mae.Id, 5);

        var ex = await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));

        Assert.Equal("The net can't be received in a Person account.", ex.Message);
        _repository.DidNotReceive().Add(Arg.Any<Salary>());
    }

    [Fact]
    public async Task UpdateByIdAsync_UpdatesTheRecurringIncome_KeepingWhatWasGenerated()
    {
        var salary = new Salary
        {
            Id = Guid.NewGuid(), UserId = _userId, Name = "CLT", GrossAmount = 5000m, NetAmount = 4000m,
            StartDate = new DateOnly(2025, 3, 1)
        };
        var recurring = new RecurringIncome
        {
            Id = Guid.NewGuid(), UserId = _userId, SalaryId = salary.Id, AccountId = Guid.NewGuid(), DayOfMonth = 10,
            StartMonth = new DateOnly(2025, 6, 1), LastGeneratedMonth = new DateOnly(2026, 11, 1)
        };
        _repository.GetByIdAsync(salary.Id, _userId).Returns(salary);
        _recurringRepository.GetBySalaryIdAsync(salary.Id).Returns(recurring);
        var request = new UpdateSalaryRequest(
            "CLT", 5000m, 4100m, new DateOnly(2025, 1, 1), null, _bank.Id, 5);

        var result = await _service.UpdateByIdAsync(salary.Id, request, _userId);

        // The start never goes back: the months before it are not generated now
        Assert.Equal(new DateOnly(2025, 6, 1), recurring.StartMonth);
        Assert.Equal(new DateOnly(2026, 11, 1), recurring.LastGeneratedMonth);
        Assert.Equal((_bank.Id, 5), (recurring.AccountId, recurring.DayOfMonth));
        _recurringRepository.DidNotReceive().Add(Arg.Any<RecurringIncome>());
        Assert.Equal(5, result!.PayDay);
    }

    [Fact]
    public async Task UpdateByIdAsync_KeepsThePayment_WhenTheRequestHasNone()
    {
        var salary = new Salary { Id = Guid.NewGuid(), UserId = _userId, Name = "CLT", StartDate = new DateOnly(2025, 3, 1) };
        var recurring = new RecurringIncome
        {
            Id = Guid.NewGuid(), UserId = _userId, SalaryId = salary.Id, AccountId = _bank.Id, DayOfMonth = 10,
            StartMonth = new DateOnly(2025, 3, 1)
        };
        _repository.GetByIdAsync(salary.Id, _userId).Returns(salary);
        _recurringRepository.GetBySalaryIdAsync(salary.Id).Returns(recurring);

        await _service.UpdateByIdAsync(salary.Id,
            new UpdateSalaryRequest("CLT nova", 5000m, 4000m, new DateOnly(2025, 3, 1), new DateOnly(2027, 1, 15)), _userId);

        Assert.Equal((_bank.Id, 10, "CLT nova"), (recurring.AccountId, recurring.DayOfMonth, recurring.Description));
        Assert.Equal(new DateOnly(2027, 1, 1), recurring.EndMonth);
    }

    [Fact]
    public async Task DeleteByIdAsync_RemovesTheRecurringIncome_WhenNothingWasGenerated()
    {
        var salary = new Salary { Id = Guid.NewGuid(), UserId = _userId, Name = "Empresa" };
        var recurring = new RecurringIncome { Id = Guid.NewGuid(), SalaryId = salary.Id };
        _repository.GetByIdAsync(salary.Id, _userId).Returns(salary);
        _recurringRepository.GetBySalaryIdAsync(salary.Id).Returns(recurring);
        _repository.SaveChangesAsync().Returns(true);

        Assert.True(await _service.DeleteByIdAsync(salary.Id, _userId));

        _recurringRepository.Received(1).Remove(recurring);
        _repository.Received(1).Remove(salary);
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenEndDateIsBeforeStartDate()
    {
        var request = new CreateSalaryRequest("Emprego", 2000m, 1500m, new DateOnly(2026, 2, 1), new DateOnly(2026, 1, 1));

        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));

        _repository.DidNotReceive().Add(Arg.Any<Salary>());
    }

    [Fact]
    public async Task CreateAsync_AddsSalary_WhenDatesAreValid()
    {
        var request = new CreateSalaryRequest("Emprego", 2000m, 1500m, new DateOnly(2026, 1, 1), null);

        var result = await _service.CreateAsync(request, _userId);

        Assert.NotNull(result);
        Assert.Equal(1500m, result.NetAmount);
        Assert.Null(result.EndDate);
        _repository.Received(1).Add(Arg.Is<Salary>(s => s.UserId == _userId && s.GrossAmount == 2000m));
    }

    [Fact]
    public async Task UpdateByIdAsync_ReturnsNull_WhenSalaryNotFound()
    {
        var id = Guid.NewGuid();
        _repository.GetByIdAsync(id, _userId).Returns((Salary?)null);
        var request = new UpdateSalaryRequest("Emprego", 2000m, 1500m, new DateOnly(2026, 1, 1), null);

        var result = await _service.UpdateByIdAsync(id, request, _userId);

        Assert.Null(result);
    }

    [Fact]
    public async Task UpdateByIdAsync_UpdatesAllFields()
    {
        var salary = new Salary
        {
            Id = Guid.NewGuid(), UserId = _userId, Name = "Antigo",
            GrossAmount = 1000m, NetAmount = 800m, StartDate = new DateOnly(2025, 1, 1)
        };
        _repository.GetByIdAsync(salary.Id, _userId).Returns(salary);
        var request = new UpdateSalaryRequest("Novo", 3000m, 2400m, new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31));

        var result = await _service.UpdateByIdAsync(salary.Id, request, _userId);

        Assert.NotNull(result);
        Assert.Equal("Novo", salary.Name);
        Assert.Equal(3000m, salary.GrossAmount);
        Assert.Equal(2400m, salary.NetAmount);
        Assert.Equal(new DateOnly(2026, 12, 31), salary.EndDate);
        Assert.NotNull(salary.UpdatedAt);
    }

    [Fact]
    public async Task DeleteByIdAsync_Throws_WhenSalaryHasPayslips()
    {
        var salary = new Salary { Id = Guid.NewGuid(), UserId = _userId, Name = "Empresa" };
        _repository.GetByIdAsync(salary.Id, _userId).Returns(salary);
        _repository.HasPayslipsAsync(salary.Id).Returns(true);

        await Assert.ThrowsAsync<ConflictException>(() => _service.DeleteByIdAsync(salary.Id, _userId));

        _repository.DidNotReceive().Remove(Arg.Any<Salary>());
    }
}
