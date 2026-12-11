using Finance.Entities;
using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Features.RecurringIncomes;
using Finance.Features.RecurringTransfers;
using Finance.Features.Transfers;
using Finance.Shared;
using Finance.Tests.Features.RecurringIncomes;
using NSubstitute;

namespace Finance.Tests.Features.RecurringTransfers;

public class RecurringTransferServiceTests
{
    private readonly IRecurringTransferRepository _repository = Substitute.For<IRecurringTransferRepository>();
    private readonly IAccountRepository _accountRepository = Substitute.For<IAccountRepository>();
    private readonly IRecurringIncomeRepository _incomeRepository = Substitute.For<IRecurringIncomeRepository>();
    private readonly IRecurringIncomeService _incomeService = Substitute.For<IRecurringIncomeService>();
    private readonly ITransferRepository _transferRepository = Substitute.For<ITransferRepository>();
    private readonly FixedTimeProvider _clock = new(new DateTime(2027, 3, 10, 12, 0, 0));
    private readonly RecurringTransferService _service;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Account _itau;
    private readonly Account _picpay;
    private readonly Account _card;
    private readonly RecurringIncome _salary;

    public RecurringTransferServiceTests()
    {
        _service = new RecurringTransferService(
            _repository, _accountRepository, _incomeRepository, _incomeService, _transferRepository, _clock);

        _itau = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Itaú salário", Type = AccountType.Bank };
        _picpay = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Picpay saldo", Type = AccountType.Bank };
        _card = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Picpay", Type = AccountType.CreditCard };
        foreach (var account in new[] { _itau, _picpay, _card })
        {
            _accountRepository.GetByIdAsync(account.Id, _userId).Returns(account);
        }

        _salary = new RecurringIncome
        {
            Id = Guid.NewGuid(), UserId = _userId, Description = "Salário", AccountId = _itau.Id,
            Salary = new Salary { NetAmount = 1897.03m }
        };
        _incomeRepository.GetByIdAsync(_salary.Id, _userId).Returns(_salary);
    }

    private SaveRecurringTransferRequest Save(decimal? amount = null, Guid? incomeId = null) =>
        new(" Pix do salário ", 1, _itau.Id, _picpay.Id, new DateOnly(2027, 1, 20), amount, incomeId);

    [Fact]
    public async Task CreateAsync_FixedAmount_NormalizesMonthsAndTrims()
    {
        var result = await _service.CreateAsync(Save(500m) with { EndMonth = new DateOnly(2027, 12, 31) }, _userId);

        Assert.Equal("Pix do salário", result.Description);
        Assert.Equal(500m, result.Amount);
        Assert.Equal(500m, result.EstimatedAmount);
        Assert.Null(result.RecurringIncomeId);
        Assert.Equal(new DateOnly(2027, 1, 1), result.StartMonth);
        Assert.Equal(new DateOnly(2027, 12, 1), result.EndMonth);
        Assert.True(result.IsActive);
        _repository.Received(1).Add(Arg.Is<RecurringTransfer>(r =>
            r.UserId == _userId && r.FromAccountId == _itau.Id && r.ToAccountId == _picpay.Id && r.DayOfMonth == 1));
    }

    [Fact]
    public async Task CreateAsync_FromRecurringIncome_EstimatesWithTheSalaryNet()
    {
        var result = await _service.CreateAsync(Save(incomeId: _salary.Id), _userId);

        Assert.Null(result.Amount);
        Assert.Equal(_salary.Id, result.RecurringIncomeId);
        Assert.Equal("Salário", result.RecurringIncomeDescription);
        Assert.Equal(1897.03m, result.EstimatedAmount);
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public async Task CreateAsync_NeedsExactlyOneAmountSource(bool withAmount, bool withIncome)
    {
        var request = Save(withAmount ? 10m : null, withIncome ? _salary.Id : null);

        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));
    }

    [Fact]
    public async Task CreateAsync_SameAccount_Throws()
    {
        var request = Save(10m) with { ToAccountId = _itau.Id };

        var error = await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));
        Assert.Contains("different", error.Message);
    }

    [Fact]
    public async Task CreateAsync_CreditCardAccount_Throws()
    {
        var request = Save(10m) with { ToAccountId = _card.Id };

        var error = await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));
        Assert.Contains("bank and cash", error.Message);
    }

    [Fact]
    public async Task CreateAsync_UnknownAccountOrIncome_Throws()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.CreateAsync(Save(10m) with { FromAccountId = Guid.NewGuid() }, _userId));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.CreateAsync(Save(incomeId: Guid.NewGuid()), _userId));
    }

    [Fact]
    public async Task CreateAsync_EndBeforeStart_Throws()
    {
        var request = Save(10m) with { EndMonth = new DateOnly(2026, 12, 1) };

        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));
    }

    [Fact]
    public async Task UpdateByIdAsync_SwitchesFromIncomeToFixedAmount()
    {
        var existing = new RecurringTransfer
        {
            Id = Guid.NewGuid(), UserId = _userId, RecurringIncomeId = _salary.Id, RecurringIncome = _salary,
            FromAccountId = _itau.Id, ToAccountId = _picpay.Id, DayOfMonth = 1, StartMonth = new DateOnly(2027, 1, 1)
        };
        _repository.GetByIdAsync(existing.Id, _userId).Returns(existing);

        var result = await _service.UpdateByIdAsync(existing.Id, Save(300m), _userId);

        Assert.Equal(300m, result.Amount);
        Assert.Null(result.RecurringIncomeId);
        Assert.Null(existing.RecurringIncome);
        Assert.NotNull(existing.UpdatedAt);
    }

    [Fact]
    public async Task UpdateByIdAsync_NotFound_Throws()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.UpdateByIdAsync(Guid.NewGuid(), Save(10m), _userId));
    }

    [Fact]
    public async Task GetAllAsync_EndedBeforeThisMonth_IsInactive()
    {
        _repository.GetAllByUserIdAsync(_userId).Returns([
            new RecurringTransfer { Amount = 10m, StartMonth = new DateOnly(2026, 1, 1), EndMonth = new DateOnly(2027, 2, 1) },
            new RecurringTransfer { Amount = 10m, StartMonth = new DateOnly(2026, 1, 1), EndMonth = new DateOnly(2027, 3, 1) }
        ]);

        var result = await _service.GetAllAsync(_userId);

        Assert.False(result[0].IsActive);
        Assert.True(result[1].IsActive);
    }

    [Fact]
    public async Task DeleteByIdAsync_RemovesOrSaysNotFound()
    {
        var existing = new RecurringTransfer { Id = Guid.NewGuid(), UserId = _userId };
        _repository.GetByIdAsync(existing.Id, _userId).Returns(existing);
        _repository.SaveChangesAsync().Returns(true);

        Assert.True(await _service.DeleteByIdAsync(existing.Id, _userId));
        Assert.False(await _service.DeleteByIdAsync(Guid.NewGuid(), _userId));
        _repository.Received(1).Remove(existing);
    }

    private RecurringTransfer Pending(decimal? amount, DateOnly start, int day = 1, DateOnly? last = null, DateOnly? end = null)
    {
        var recurring = new RecurringTransfer
        {
            Id = Guid.NewGuid(), UserId = _userId, Description = "Pix do salário", Amount = amount,
            RecurringIncomeId = amount == null ? _salary.Id : null, DayOfMonth = day, FromAccountId = _itau.Id,
            ToAccountId = _picpay.Id, StartMonth = start, LastGeneratedMonth = last, EndMonth = end
        };
        _repository.GetPendingAsync(_userId, new DateOnly(2027, 3, 1)).Returns([recurring]);
        return recurring;
    }

    private List<Transfer> Added() =>
        _transferRepository.ReceivedCalls().Select(c => (Transfer)c.GetArguments()[0]!).ToList();

    [Fact]
    public async Task GenerateAsync_GeneratesTheRecurringIncomesFirst()
    {
        _repository.GetPendingAsync(_userId, Arg.Any<DateOnly>()).Returns([]);

        await _service.GenerateAsync(_userId);

        Received.InOrder(() =>
        {
            _incomeService.GenerateAsync(_userId);
            _repository.BeginGenerationAsync(_userId);
        });
    }

    [Fact]
    public async Task GenerateAsync_FixedAmount_EveryMissingMonthOnItsDay()
    {
        var recurring = Pending(500m, new DateOnly(2027, 1, 1), day: 31);

        var result = await _service.GenerateAsync(_userId);

        Assert.Equal(3, result.TransfersCreated);
        Assert.Equal(
            [new DateOnly(2027, 1, 31), new DateOnly(2027, 2, 28), new DateOnly(2027, 3, 31)],
            Added().Select(t => t.Date));
        Assert.All(Added(), t =>
        {
            Assert.Equal(500m, t.Amount);
            Assert.Equal(_itau.Id, t.FromAccountId);
            Assert.Equal(_picpay.Id, t.ToAccountId);
            Assert.Equal(recurring.Id, t.RecurringTransferId);
            Assert.Equal("Pix do salário", t.Description);
        });
        Assert.Equal(new DateOnly(2027, 3, 1), recurring.LastGeneratedMonth);
    }

    [Fact]
    public async Task GenerateAsync_FromIncome_TakesWhatItBroughtThatMonth()
    {
        var recurring = Pending(null, new DateOnly(2027, 2, 1));
        _repository.GetIncomeOfMonthAsync(_salary, new DateOnly(2027, 2, 1)).Returns(new IncomeOfMonth(1897.03m, new DateOnly(2027, 2, 1)));
        _repository.GetIncomeOfMonthAsync(_salary, new DateOnly(2027, 3, 1)).Returns(new IncomeOfMonth(1950.10m, new DateOnly(2027, 3, 1)));

        await _service.GenerateAsync(_userId);

        Assert.Equal([1897.03m, 1950.10m], Added().Select(t => t.Amount));
        Assert.Equal(new DateOnly(2027, 3, 1), recurring.LastGeneratedMonth);
    }

    [Fact]
    public async Task GenerateAsync_FromIncome_ArrivingLater_GoesOnTheIncomeDay()
    {
        Pending(null, new DateOnly(2027, 3, 1), day: 1);
        _repository.GetIncomeOfMonthAsync(_salary, new DateOnly(2027, 3, 1)).Returns(new IncomeOfMonth(1897.03m, new DateOnly(2027, 3, 5)));

        await _service.GenerateAsync(_userId);

        Assert.Equal(new DateOnly(2027, 3, 5), Added().Single().Date);
    }

    [Fact]
    public async Task GenerateAsync_FromIncome_CurrentMonthWithoutIncome_Waits()
    {
        var recurring = Pending(null, new DateOnly(2027, 2, 1));
        _repository.GetIncomeOfMonthAsync(_salary, new DateOnly(2027, 2, 1)).Returns(new IncomeOfMonth(1897.03m, new DateOnly(2027, 2, 1)));

        var result = await _service.GenerateAsync(_userId);

        Assert.Equal(1, result.TransfersCreated);
        Assert.Equal(new DateOnly(2027, 2, 1), recurring.LastGeneratedMonth); // March is tried again next time
    }

    [Fact]
    public async Task GenerateAsync_FromIncome_PastMonthWithoutIncome_IsSkipped()
    {
        var recurring = Pending(null, new DateOnly(2027, 1, 1));
        _repository.GetIncomeOfMonthAsync(_salary, new DateOnly(2027, 3, 1)).Returns(new IncomeOfMonth(1897.03m, new DateOnly(2027, 3, 1)));

        await _service.GenerateAsync(_userId);

        Assert.Equal([new DateOnly(2027, 3, 1)], Added().Select(t => t.Date));
        Assert.Equal(new DateOnly(2027, 3, 1), recurring.LastGeneratedMonth);
    }

    [Fact]
    public async Task GenerateAsync_FromIncome_NothingYetAtAll_LeavesItUntouched()
    {
        var recurring = Pending(null, new DateOnly(2027, 3, 1));

        var result = await _service.GenerateAsync(_userId);

        Assert.Equal(0, result.TransfersCreated);
        Assert.Null(recurring.LastGeneratedMonth);
    }

    [Fact]
    public async Task GenerateAsync_StopsAtTheEndMonth()
    {
        var recurring = Pending(100m, new DateOnly(2027, 1, 1), last: new DateOnly(2027, 1, 1), end: new DateOnly(2027, 2, 1));

        await _service.GenerateAsync(_userId);

        Assert.Equal([new DateOnly(2027, 2, 1)], Added().Select(t => t.Date));
        Assert.Equal(new DateOnly(2027, 2, 1), recurring.LastGeneratedMonth);
    }
}
