using Finance.DTOs.Payslip;
using Finance.Entities;
using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Features.Categories;
using Finance.Features.Incomes;
using Finance.Interfaces;
using Finance.Services;
using Finance.Shared;
using NSubstitute;

namespace Finance.Tests.Services;

public class PayslipServiceTests
{
    private readonly IPayslipRepository _payslipRepository = Substitute.For<IPayslipRepository>();
    private readonly ISalaryRepository _salaryRepository = Substitute.For<ISalaryRepository>();
    private readonly IAccountRepository _accountRepository = Substitute.For<IAccountRepository>();
    private readonly ICategoryRepository _categoryRepository = Substitute.For<ICategoryRepository>();
    private readonly IIncomeRepository _incomeRepository = Substitute.For<IIncomeRepository>();
    private readonly PayslipService _service;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Salary _salary;
    private readonly Account _account;
    private readonly Account _person;
    private readonly Category _incomeCategory;

    public PayslipServiceTests()
    {
        _service = new PayslipService(
            _payslipRepository, _salaryRepository, _accountRepository, _categoryRepository, _incomeRepository);

        _salary = new Salary
        {
            Id = Guid.NewGuid(), UserId = _userId, Name = "Empresa", GrossAmount = 5000m, NetAmount = 4000m,
            StartDate = new DateOnly(2026, 3, 1)
        };
        _salaryRepository.GetByIdAsync(_salary.Id, _userId).Returns(_salary);

        _account = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Nubank", Type = AccountType.Bank };
        _person = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Mãe", Type = AccountType.Person };
        _accountRepository.GetByIdAsync(_account.Id, _userId).Returns(_account);
        _accountRepository.GetByIdAsync(_person.Id, _userId).Returns(_person);

        _incomeCategory = new Category { Id = Guid.NewGuid(), UserId = _userId, Name = "Salário", Type = CategoryType.Income };
        _categoryRepository.GetByIdAsync(_incomeCategory.Id, _userId).Returns(_incomeCategory);

        _payslipRepository
            .GetRepaidAmountsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<IReadOnlyCollection<Guid>?>())
            .Returns(new Dictionary<Guid, decimal>());
        _payslipRepository.GetOpenAdvancesAsync(_userId, Arg.Any<int>(), Arg.Any<int>()).Returns([]);
    }

    private CreatePayslipRequest Create(int month = 12, params PayslipItemRequest[] items) =>
        new(_salary.Id, 2026, month, new DateOnly(2027, 1, 5), _account.Id, 5000m, _incomeCategory.Id, items);

    private static PayslipItemRequest Line(PayslipItemType type, string description, decimal amount,
        int? installments = null, Guid? advanceId = null, Guid? id = null) =>
        new(type, description, amount, installments, advanceId, id);

    private Payslip Existing(int month, params PayslipItem[] items)
    {
        var payslip = new Payslip
        {
            Id = Guid.NewGuid(), UserId = _userId, SalaryId = _salary.Id, Salary = _salary, Year = 2026, Month = month,
            PayDate = new DateOnly(2026, month, 28), AccountId = _account.Id, GrossAmount = 5000m,
            IncomeId = Guid.NewGuid(), Items = items.ToList()
        };
        foreach (var item in items) item.Payslip = payslip;
        _payslipRepository.GetByIdAsync(payslip.Id, _userId).Returns(payslip);
        return payslip;
    }

    [Fact]
    public async Task CreateAsync_ComputesNetAndGeneratesTheIncome()
    {
        var request = Create(12,
            Line(PayslipItemType.Earning, "Hora extra", 300m),
            Line(PayslipItemType.Deduction, "INSS", 550m),
            Line(PayslipItemType.Deduction, "VT + VR", 250m));

        var result = await _service.CreateAsync(request, _userId);

        Assert.Equal(300m, result.TotalEarnings);
        Assert.Equal(800m, result.TotalDeductions);
        Assert.Equal(4500m, result.NetAmount);
        Assert.Equal(["Hora extra", "INSS", "VT + VR"], result.Items.Select(i => i.Description));
        _payslipRepository.Received(1).Add(Arg.Is<Payslip>(p =>
            p.Income.Amount == 4500m
            && p.Income.Date == new DateOnly(2027, 1, 5)
            && p.Income.AccountId == _account.Id
            && p.Income.CategoryId == _incomeCategory.Id
            && p.Income.Description == "Empresa 12/2026"
            && p.Income.UserId == _userId));
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenTheMonthAlreadyHasAPayslip()
    {
        _payslipRepository.ExistsForMonthAsync(_salary.Id, 2026, 12).Returns(true);

        await Assert.ThrowsAsync<ConflictException>(() => _service.CreateAsync(Create(), _userId));

        _payslipRepository.DidNotReceive().Add(Arg.Any<Payslip>());
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenTheMonthIsOutsideTheSalaryPeriod()
    {
        var ex = await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(Create(month: 2), _userId));

        Assert.Contains("salary period", ex.Message);
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenTheAccountIsAPerson()
    {
        var request = Create() with { AccountId = _person.Id };

        var ex = await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));

        Assert.Contains("Person", ex.Message);
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenTheNetIsNotPositive()
    {
        var request = Create(12, Line(PayslipItemType.Deduction, "Tudo", 5000m));

        var ex = await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));

        Assert.Contains("0.00", ex.Message);
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenAnAdvanceHasNoInstallmentCount()
    {
        var request = Create(12, Line(PayslipItemType.Advance, "Adiantamento de férias", 2000m));

        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));
    }

    [Fact]
    public async Task CreateAsync_AddsAdvanceToTheNet()
    {
        var request = Create(12, Line(PayslipItemType.Advance, "Adiantamento de férias", 2000m, installments: 2));

        var result = await _service.CreateAsync(request, _userId);

        Assert.Equal(7000m, result.NetAmount);
        var advance = Assert.Single(result.Items);
        Assert.Equal(0m, advance.Repaid);
        Assert.Equal(2000m, advance.Remaining);
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenTheRepaymentExceedsWhatIsLeftOfTheAdvance()
    {
        var advance = new PayslipItem { Id = Guid.NewGuid(), Type = PayslipItemType.Advance, Description = "Férias", Amount = 2000m, InstallmentCount = 2 };
        Existing(11, advance);
        _payslipRepository.GetItemByIdAsync(advance.Id, _userId).Returns(advance);
        _payslipRepository
            .GetRepaidAmountsAsync(Arg.Is<IReadOnlyCollection<Guid>>(ids => ids.Contains(advance.Id)), Arg.Any<IReadOnlyCollection<Guid>?>())
            .Returns(new Dictionary<Guid, decimal> { [advance.Id] = 1500m });
        var request = Create(12, Line(PayslipItemType.AdvanceRepayment, "Desconto férias", 600m, advanceId: advance.Id));

        var ex = await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));

        Assert.Contains("500.00", ex.Message);
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenTheAdvanceIsNotFromAnEarlierMonth()
    {
        var advance = new PayslipItem { Id = Guid.NewGuid(), Type = PayslipItemType.Advance, Description = "Férias", Amount = 2000m, InstallmentCount = 2 };
        Existing(12, advance);
        _payslipRepository.GetItemByIdAsync(advance.Id, _userId).Returns(advance);
        var request = Create(12, Line(PayslipItemType.AdvanceRepayment, "Desconto férias", 1000m, advanceId: advance.Id));

        var ex = await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));

        Assert.Contains("later month", ex.Message);
    }

    [Fact]
    public async Task CreateAsync_DiscountsTheRepaymentFromTheNet()
    {
        var advance = new PayslipItem { Id = Guid.NewGuid(), Type = PayslipItemType.Advance, Description = "Férias", Amount = 2000m, InstallmentCount = 2 };
        Existing(11, advance);
        _payslipRepository.GetItemByIdAsync(advance.Id, _userId).Returns(advance);
        var request = Create(12, Line(PayslipItemType.AdvanceRepayment, "Desconto férias", 1000m, advanceId: advance.Id));

        var result = await _service.CreateAsync(request, _userId);

        Assert.Equal(4000m, result.NetAmount);
        Assert.Equal(advance.Id, Assert.Single(result.Items).AdvanceId);
    }

    [Fact]
    public async Task UpdateByIdAsync_KeepsLinesByIdAndUpdatesTheIncome()
    {
        var inss = new PayslipItem { Id = Guid.NewGuid(), Type = PayslipItemType.Deduction, Description = "INSS", Amount = 500m };
        var vt = new PayslipItem { Id = Guid.NewGuid(), Type = PayslipItemType.Deduction, Description = "VT", Amount = 200m };
        var payslip = Existing(11, inss, vt);
        var income = new Income { Id = payslip.IncomeId, UserId = _userId, AccountId = _account.Id, Amount = 4300m };
        _incomeRepository.GetByIdAsync(payslip.IncomeId, _userId).Returns(income);
        var request = new UpdatePayslipRequest(2026, 11, new DateOnly(2026, 12, 5), _account.Id, 5200m, null,
            [Line(PayslipItemType.Deduction, "INSS", 550m, id: inss.Id), Line(PayslipItemType.Earning, "Bônus", 100m)]);

        var result = await _service.UpdateByIdAsync(payslip.Id, request, _userId);

        Assert.Equal(4750m, result.NetAmount);
        Assert.Contains(inss, payslip.Items);
        Assert.DoesNotContain(vt, payslip.Items);
        Assert.Equal(550m, inss.Amount);
        Assert.Equal(4750m, income.Amount);
        Assert.Equal(new DateOnly(2026, 12, 5), income.Date);
        Assert.Equal("Empresa 11/2026", income.Description);
    }

    [Fact]
    public async Task UpdateByIdAsync_Throws_WhenRemovingAnAdvanceAlreadyPaidBack()
    {
        var advance = new PayslipItem { Id = Guid.NewGuid(), Type = PayslipItemType.Advance, Description = "Férias", Amount = 2000m, InstallmentCount = 2 };
        var payslip = Existing(11, advance);
        _payslipRepository
            .GetRepaidAmountsAsync(Arg.Is<IReadOnlyCollection<Guid>>(ids => ids.Contains(advance.Id)), Arg.Any<IReadOnlyCollection<Guid>?>())
            .Returns(new Dictionary<Guid, decimal> { [advance.Id] = 1000m });
        var request = new UpdatePayslipRequest(2026, 11, new DateOnly(2026, 11, 28), _account.Id, 5000m, null, []);

        await Assert.ThrowsAsync<ConflictException>(() => _service.UpdateByIdAsync(payslip.Id, request, _userId));
    }

    [Fact]
    public async Task UpdateByIdAsync_ThrowsNotFound_WhenThePayslipDoesNotExist()
    {
        var request = new UpdatePayslipRequest(2026, 11, new DateOnly(2026, 11, 28), _account.Id, 5000m);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.UpdateByIdAsync(Guid.NewGuid(), request, _userId));
    }

    [Fact]
    public async Task DeleteByIdAsync_RemovesThePayslipAndItsIncome()
    {
        var payslip = Existing(11);
        var income = new Income { Id = payslip.IncomeId, UserId = _userId };
        _incomeRepository.GetByIdAsync(payslip.IncomeId, _userId).Returns(income);
        _payslipRepository.SaveChangesAsync().Returns(true);

        var result = await _service.DeleteByIdAsync(payslip.Id, _userId);

        Assert.True(result);
        _payslipRepository.Received(1).Remove(payslip);
        _incomeRepository.Received(1).Remove(income);
    }

    [Fact]
    public async Task DeleteByIdAsync_Throws_WhenAnAdvanceWasAlreadyPaidBack()
    {
        var advance = new PayslipItem { Id = Guid.NewGuid(), Type = PayslipItemType.Advance, Description = "Férias", Amount = 2000m, InstallmentCount = 2 };
        var payslip = Existing(11, advance);
        _payslipRepository.HasRepaymentsAsync(Arg.Is<IReadOnlyCollection<Guid>>(ids => ids.Contains(advance.Id))).Returns(true);

        await Assert.ThrowsAsync<ConflictException>(() => _service.DeleteByIdAsync(payslip.Id, _userId));

        _payslipRepository.DidNotReceive().Remove(Arg.Any<Payslip>());
    }

    [Fact]
    public async Task GetDraftAsync_CopiesDeductionsAndPayDayFromThePreviousPayslip()
    {
        var previous = new Payslip
        {
            SalaryId = _salary.Id, Year = 2026, Month = 11, PayDate = new DateOnly(2026, 12, 5),
            AccountId = _account.Id, CategoryId = _incomeCategory.Id,
            Items =
            [
                new PayslipItem { Id = Guid.CreateVersion7(), Type = PayslipItemType.Deduction, Description = "INSS", Amount = 550m },
                new PayslipItem { Id = Guid.CreateVersion7(), Type = PayslipItemType.Earning, Description = "Hora extra", Amount = 300m },
            ]
        };
        _payslipRepository.GetPreviousAsync(_salary.Id, 2026, 12, _userId).Returns(previous);

        var draft = await _service.GetDraftAsync(_salary.Id, 2026, 12, _userId);

        Assert.Equal(5000m, draft.GrossAmount);
        Assert.Equal(new DateOnly(2027, 1, 5), draft.PayDate);
        Assert.Equal(_account.Id, draft.AccountId);
        Assert.Equal(_incomeCategory.Id, draft.CategoryId);
        var line = Assert.Single(draft.Items);
        Assert.Equal("INSS", line.Description);
        Assert.Equal(4450m, draft.NetAmount);
    }

    [Fact]
    public async Task GetDraftAsync_SuggestsTheNextInstallmentOfOpenAdvances()
    {
        var advance = new PayslipItem
        {
            Id = Guid.NewGuid(), Type = PayslipItemType.Advance, Description = "Adiantamento de férias",
            Amount = 1000m, InstallmentCount = 3,
            Repayments = [new PayslipItem { Type = PayslipItemType.AdvanceRepayment, Amount = 333.33m }]
        };
        _payslipRepository.GetOpenAdvancesAsync(_userId, 2026, 12).Returns([advance]);

        var draft = await _service.GetDraftAsync(_salary.Id, 2026, 12, _userId);

        var line = Assert.Single(draft.Items);
        Assert.Equal(PayslipItemType.AdvanceRepayment, line.Type);
        Assert.Equal(advance.Id, line.AdvanceId);
        Assert.Equal(333.34m, line.Amount); // 666.67 left in 2 installments
        Assert.Equal("Adiantamento de férias – desconto 2/3", line.Description);
        Assert.Equal(new DateOnly(2026, 12, 31), draft.PayDate);
        Assert.Null(draft.AccountId);
    }

    [Fact]
    public async Task GetDraftAsync_Throws_WhenTheMonthAlreadyHasAPayslip()
    {
        _payslipRepository.ExistsForMonthAsync(_salary.Id, 2026, 12).Returns(true);

        await Assert.ThrowsAsync<ConflictException>(() => _service.GetDraftAsync(_salary.Id, 2026, 12, _userId));
    }
}
