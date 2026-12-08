using Finance.Entities;
using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Features.Categories;
using Finance.Features.Incomes;
using Finance.Shared;
using NSubstitute;

namespace Finance.Tests.Features.Incomes;

public class IncomeServiceTests
{
    private readonly IIncomeRepository _incomeRepository = Substitute.For<IIncomeRepository>();
    private readonly IAccountRepository _accountRepository = Substitute.For<IAccountRepository>();
    private readonly ICategoryRepository _categoryRepository = Substitute.For<ICategoryRepository>();
    private readonly IncomeService _service;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Account _account;
    private readonly Category _incomeCategory;
    private readonly Category _expenseCategory;

    public IncomeServiceTests()
    {
        _service = new IncomeService(_incomeRepository, _accountRepository, _categoryRepository);
        _account = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Nubank" };
        _accountRepository.GetByIdAsync(_account.Id, _userId).Returns(_account);

        _incomeCategory = new Category { Id = Guid.NewGuid(), UserId = _userId, Name = "Salário", Type = CategoryType.Income };
        _expenseCategory = new Category { Id = Guid.NewGuid(), UserId = _userId, Name = "Mercado", Type = CategoryType.Expense };
        _categoryRepository.GetByIdAsync(_incomeCategory.Id, _userId).Returns(_incomeCategory);
        _categoryRepository.GetByIdAsync(_expenseCategory.Id, _userId).Returns(_expenseCategory);
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenAccountDoesNotBelongToTheUser()
    {
        var otherAccountId = Guid.NewGuid();
        _accountRepository.GetByIdAsync(otherAccountId, _userId).Returns((Account?)null);
        var request = new CreateIncomeRequest(otherAccountId, 3000m, new DateOnly(2026, 6, 5), "Salário");

        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));

        _incomeRepository.DidNotReceive().Add(Arg.Any<Income>());
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenCategoryIsOfTypeExpense()
    {
        var request = new CreateIncomeRequest(_account.Id, 3000m, new DateOnly(2026, 6, 5), "Salário", _expenseCategory.Id);

        var ex = await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));

        Assert.Contains("Income", ex.Message);
    }

    [Fact]
    public async Task CreateAsync_AddsIncomeToTheAccount()
    {
        var request = new CreateIncomeRequest(_account.Id, 3000m, new DateOnly(2026, 6, 5), "Salário", _incomeCategory.Id);

        var result = await _service.CreateAsync(request, _userId);

        Assert.Equal(_account.Id, result.AccountId);
        Assert.Equal(_incomeCategory.Id, result.CategoryId);
        Assert.Equal(3000m, result.Amount);
        _incomeRepository.Received(1).Add(Arg.Is<Income>(i => i.UserId == _userId && i.AccountId == _account.Id));
    }

    [Fact]
    public async Task UpdateByIdAsync_ThrowsNotFound_WhenIncomeDoesNotExist()
    {
        var id = Guid.NewGuid();
        _incomeRepository.GetByIdAsync(id, _userId).Returns((Income?)null);
        var request = new UpdateIncomeRequest(_account.Id, 10m, new DateOnly(2026, 6, 5), "Freela");

        await Assert.ThrowsAsync<NotFoundException>(() => _service.UpdateByIdAsync(id, request, _userId));
    }

    [Fact]
    public async Task UpdateByIdAsync_UpdatesFields()
    {
        var income = new Income
        {
            Id = Guid.NewGuid(), UserId = _userId, AccountId = _account.Id,
            Amount = 100m, Date = new DateOnly(2026, 6, 1), Description = "Freela"
        };
        _incomeRepository.GetByIdAsync(income.Id, _userId).Returns(income);
        var request = new UpdateIncomeRequest(_account.Id, 250m, new DateOnly(2026, 6, 10), "Freela (editado)", _incomeCategory.Id);

        var result = await _service.UpdateByIdAsync(income.Id, request, _userId);

        Assert.Equal(250m, result.Amount);
        Assert.Equal(_incomeCategory.Id, income.CategoryId);
        Assert.Equal("Freela (editado)", income.Description);
        Assert.NotNull(income.UpdatedAt);
    }

    [Fact]
    public async Task GetAllByUserIdAsync_Throws_WhenFromIsLaterThanTo()
    {
        var filter = new TransactionFilter { From = new DateOnly(2026, 2, 1), To = new DateOnly(2026, 1, 1) };

        await Assert.ThrowsAsync<ArgumentException>(() => _service.GetAllByUserIdAsync(_userId, filter, new PaginationQuery()));

        await _incomeRepository.DidNotReceive().GetPagedByUserIdAsync(
            Arg.Any<Guid>(), Arg.Any<TransactionFilter>(), Arg.Any<int>(), Arg.Any<int>());
    }

    [Fact]
    public async Task GetAllByUserIdAsync_PassesFilterAndDefaultPaginationToRepository()
    {
        var filter = new TransactionFilter { From = new DateOnly(2026, 1, 1), To = new DateOnly(2026, 1, 31), AccountId = _account.Id };
        _incomeRepository.GetPagedByUserIdAsync(_userId, filter, 1, 20).Returns((new List<Income>(), 0));

        var result = await _service.GetAllByUserIdAsync(_userId, filter, new PaginationQuery());

        Assert.Empty(result.Items);
        Assert.Equal(0, result.TotalPages);
        await _incomeRepository.Received(1).GetPagedByUserIdAsync(_userId, filter, 1, 20);
    }

    [Fact]
    public async Task GetAllByUserIdAsync_CalculatesTotalPages()
    {
        var filter = new TransactionFilter();
        var lastPage = new List<Income>
        {
            new() { Id = Guid.NewGuid(), UserId = _userId, AccountId = _account.Id, Amount = 1m, Description = "a" },
            new() { Id = Guid.NewGuid(), UserId = _userId, AccountId = _account.Id, Amount = 2m, Description = "b" }
        };
        _incomeRepository.GetPagedByUserIdAsync(_userId, filter, 3, 20).Returns((lastPage, 42));

        var result = await _service.GetAllByUserIdAsync(_userId, filter, new PaginationQuery { Page = 3, PageSize = 20 });

        Assert.Equal(2, result.Items.Count);
        Assert.Equal(3, result.Page);
        Assert.Equal(42, result.TotalCount);
        Assert.Equal(3, result.TotalPages);
    }

    [Fact]
    public async Task DeleteByIdAsync_ReturnsFalse_WhenIncomeNotFound()
    {
        var id = Guid.NewGuid();
        _incomeRepository.GetByIdAsync(id, _userId).Returns((Income?)null);

        var result = await _service.DeleteByIdAsync(id, _userId);

        Assert.False(result);
        _incomeRepository.DidNotReceive().Remove(Arg.Any<Income>());
    }

    [Fact]
    public async Task UpdateByIdAsync_Throws_WhenIncomeWasGeneratedByAPayslip()
    {
        var income = new Income { Id = Guid.NewGuid(), UserId = _userId, AccountId = _account.Id, Amount = 4000m };
        _incomeRepository.GetByIdAsync(income.Id, _userId).Returns(income);
        _incomeRepository.IsGeneratedByPayslipAsync(income.Id).Returns(true);
        var request = new UpdateIncomeRequest(_account.Id, 10m, new DateOnly(2026, 6, 5), "Salário");

        await Assert.ThrowsAsync<ConflictException>(() => _service.UpdateByIdAsync(income.Id, request, _userId));

        Assert.Equal(4000m, income.Amount);
    }

    [Fact]
    public async Task DeleteByIdAsync_Throws_WhenIncomeWasGeneratedByAPayslip()
    {
        var income = new Income { Id = Guid.NewGuid(), UserId = _userId, AccountId = _account.Id };
        _incomeRepository.GetByIdAsync(income.Id, _userId).Returns(income);
        _incomeRepository.IsGeneratedByPayslipAsync(income.Id).Returns(true);

        await Assert.ThrowsAsync<ConflictException>(() => _service.DeleteByIdAsync(income.Id, _userId));

        _incomeRepository.DidNotReceive().Remove(Arg.Any<Income>());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task UpdateAndDelete_Conflict_WhenTheIncomeIsARefund(bool update)
    {
        var income = new Income { Id = Guid.NewGuid(), UserId = _userId, AccountId = _account.Id, Amount = 10m, RefundOfExpenseId = Guid.NewGuid() };
        _incomeRepository.GetByIdAsync(income.Id, _userId).Returns(income);
        var request = new UpdateIncomeRequest(_account.Id, 20m, new DateOnly(2026, 6, 5), "Estorno");

        await Assert.ThrowsAsync<ConflictException>(() => update
            ? _service.UpdateByIdAsync(income.Id, request, _userId)
            : _service.DeleteByIdAsync(income.Id, _userId));

        Assert.Equal(10m, income.Amount);
        _incomeRepository.DidNotReceive().Remove(Arg.Any<Income>());
    }
}
