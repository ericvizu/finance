using Finance.Entities;
using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Features.Categories;
using Finance.Features.Installments;
using Finance.Features.Invoices;
using Finance.Shared;
using Finance.Tests.Features.RecurringIncomes;
using NSubstitute;

namespace Finance.Tests.Features.Installments;

public class InstallmentServiceTests
{
    private readonly IInstallmentRepository _repository = Substitute.For<IInstallmentRepository>();
    private readonly IAccountRepository _accountRepository = Substitute.For<IAccountRepository>();
    private readonly ICategoryRepository _categoryRepository = Substitute.For<ICategoryRepository>();
    private readonly IInvoicePeriodService _invoicePeriodService = Substitute.For<IInvoicePeriodService>();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Account _card;
    private readonly Category _category;
    private readonly InstallmentService _service;

    public InstallmentServiceTests()
    {
        // 08/12/2026 at 02h UTC is still 07/12 in Brasília
        _service = new InstallmentService(
            _repository, _accountRepository, _categoryRepository, _invoicePeriodService, new FixedTimeProvider(new DateTime(2026, 12, 8, 2, 0, 0)));
        _card = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Nubank", Type = AccountType.CreditCard };
        _category = new Category { Id = Guid.NewGuid(), UserId = _userId, Name = "Eletrônicos", Type = CategoryType.Expense };
        _accountRepository.GetByIdAsync(_card.Id, _userId).Returns(_card);
        _categoryRepository.GetByIdAsync(_category.Id, _userId).Returns(_category);
        _invoicePeriodService.GetCalendarAsync(_userId).Returns(InvoiceCalendar.Empty);
    }

    // Bought on 07/10/2026 in 6: on 07/12 (today) the third installment is the current one
    private SaveInstallmentRequest Request(decimal total = 600m, int count = 6, string date = "2026-10-07") =>
        new(_card.Id, total, count, DateOnly.Parse(date), " GPU ", _category.Id);

    [Fact]
    public async Task CreateAsync_MakesOneExpensePerInstallment_InTheFollowingMonths()
    {
        Installment? saved = null;
        _repository.Add(Arg.Do<Installment>(i => saved = i));

        var result = await _service.CreateAsync(Request(), _userId);

        Assert.NotNull(saved);
        Assert.Equal(_userId, saved.UserId);
        Assert.Equal("GPU", saved.Description);
        Assert.Equal(6, saved.Expenses.Count);
        Assert.All(saved.Expenses, e =>
        {
            Assert.Equal(_userId, e.UserId);
            Assert.Equal(_card.Id, e.AccountId);
            Assert.Equal(_category.Id, e.CategoryId);
            Assert.Equal(100m, e.Amount);
            Assert.Equal("GPU", e.Description);
        });
        Assert.Equal(
            [new DateOnly(2026, 10, 7), new DateOnly(2026, 11, 7), new DateOnly(2026, 12, 7), new DateOnly(2027, 1, 7)],
            saved.Expenses.Take(4).Select(e => e.Date));
        await _repository.Received(1).SaveChangesAsync();

        Assert.Equal("Nubank", result.AccountName);
        Assert.Equal("Eletrônicos", result.CategoryName);
        Assert.Equal(100m, result.InstallmentAmount);
        Assert.Equal(new DateOnly(2027, 3, 7), result.LastDate);
    }

    [Fact]
    public async Task CreateAsync_PutsOneInstallmentPerInvoice_OnACardWithDueDay()
    {
        // Due on the 5th, closing 7 days before, the December invoice closing on 26/11 and the next on 29/12
        _invoicePeriodService.GetCalendarAsync(_userId).Returns(new InvoiceCalendar([
            new InvoiceCalendar.Card(_card.Id, 5, 7, [
                (new DateOnly(2026, 11, 26), new DateOnly(2026, 12, 5)),
                (new DateOnly(2026, 12, 29), new DateOnly(2027, 1, 5)),
            ]),
        ]));
        Installment? saved = null;
        _repository.Add(Arg.Do<Installment>(i => saved = i));

        await _service.CreateAsync(Request(count: 3, date: "2026-11-28"), _userId);

        Assert.NotNull(saved);
        Assert.Equal(
            [new DateOnly(2026, 11, 28), new DateOnly(2026, 12, 29), new DateOnly(2027, 1, 29)],
            saved.Expenses.Select(e => e.Date));
    }

    [Fact]
    public async Task CreateAsync_KeepsTheTotalReallyPaid_WhenTheValueDoesNotSplitEvenly()
    {
        Installment? saved = null;
        _repository.Add(Arg.Do<Installment>(i => saved = i));

        var result = await _service.CreateAsync(Request(total: 6299.99m, count: 12), _userId);

        Assert.NotNull(saved);
        Assert.All(saved.Expenses, e => Assert.Equal(524.99m, e.Amount));
        Assert.Equal(6299.88m, saved.TotalAmount);
        Assert.Equal(6299.88m, result.TotalAmount);
    }

    [Fact]
    public async Task CreateAsync_ShowsWhereThePurchaseStandsToday()
    {
        var result = await _service.CreateAsync(Request(), _userId);

        // Today's installment already counts: 3 of 6
        Assert.Equal(3, result.CurrentNumber);
        Assert.Equal(300m, result.Paid);
        Assert.Equal(300m, result.Remaining);
        Assert.Equal([1, 2, 3, 4, 5, 6], result.Installments.Select(i => i.Number));
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenTheAccountIsNotTheUsers()
    {
        var request = Request() with { AccountId = Guid.NewGuid() };

        var ex = await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));

        Assert.Equal("Account not found.", ex.Message);
        _repository.DidNotReceive().Add(Arg.Any<Installment>());
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenTheCategoryIsOfTypeIncome()
    {
        var salary = new Category { Id = Guid.NewGuid(), UserId = _userId, Name = "Salário", Type = CategoryType.Income };
        _categoryRepository.GetByIdAsync(salary.Id, _userId).Returns(salary);

        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.CreateAsync(Request() with { CategoryId = salary.Id }, _userId));

        Assert.Equal("Category must be of type Expense.", ex.Message);
    }

    [Fact]
    public async Task UpdateAsync_ThrowsNotFound_WhenThePurchaseIsNotTheUsers()
    {
        var id = Guid.NewGuid();
        _repository.GetByIdAsync(id, _userId).Returns((Installment?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.UpdateAsync(id, Request(), _userId));
    }

    [Fact]
    public async Task UpdateAsync_ReplacesTheInstallments()
    {
        Installment? created = null;
        _repository.Add(Arg.Do<Installment>(i => created = i));
        await _service.CreateAsync(Request(), _userId);
        var old = created!.Expenses.ToList();
        _repository.GetByIdAsync(created.Id, _userId).Returns(created);

        var result = await _service.UpdateAsync(created.Id, Request(total: 300m, count: 3, date: "2026-12-07"), _userId);

        _repository.Received(1).RemoveExpenses(Arg.Is<IEnumerable<Expense>>(e => e.SequenceEqual(old)));
        Assert.Equal(3, created.Expenses.Count);
        Assert.NotNull(created.UpdatedAt);
        Assert.Equal(1, result.CurrentNumber);
        Assert.Equal(200m, result.Remaining);
    }

    [Fact]
    public async Task DeleteAsync_ReturnsFalse_WhenThePurchaseIsNotTheUsers()
    {
        var id = Guid.NewGuid();
        _repository.GetByIdAsync(id, _userId).Returns((Installment?)null);

        Assert.False(await _service.DeleteAsync(id, _userId));
        _repository.DidNotReceive().Remove(Arg.Any<Installment>());
    }

    [Fact]
    public async Task GetAllAsync_ListsRunningPurchasesFirst_NewestFirst()
    {
        Installment Make(string description, string firstDate, int count)
        {
            var installment = new Installment { Id = Guid.NewGuid(), UserId = _userId, Account = _card, Description = description, Count = count, FirstDate = DateOnly.Parse(firstDate) };
            installment.Expenses = InstallmentPlan.Build(100m * count, count, installment.FirstDate)
                .Select(p => new Expense { InstallmentNumber = p.Number, Date = p.Date, Amount = p.Amount }).ToList();
            return installment;
        }
        _repository.GetAllByUserIdAsync(_userId).Returns(
        [
            Make("Cadeira", "2026-01-10", 3), // finished in March
            Make("GPU", "2026-10-07", 6),
            Make("Fone", "2026-11-20", 6),
        ]);

        var result = await _service.GetAllAsync(_userId);

        Assert.Equal(["Fone", "GPU", "Cadeira"], result.Select(i => i.Description));
        Assert.Equal(3, result[2].CurrentNumber);
        Assert.Equal(0m, result[2].Remaining);
    }
}
