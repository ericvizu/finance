using Finance.Entities;
using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Features.Categories;
using Finance.Features.Expenses;
using Finance.Features.Tags;
using Finance.Shared;
using NSubstitute;

namespace Finance.Tests.Features.Expenses;

public class ExpenseServiceTests
{
    private readonly IExpenseRepository _expenseRepository = Substitute.For<IExpenseRepository>();
    private readonly IAccountRepository _accountRepository = Substitute.For<IAccountRepository>();
    private readonly ICategoryRepository _categoryRepository = Substitute.For<ICategoryRepository>();
    private readonly ITagRepository _tagRepository = Substitute.For<ITagRepository>();
    private readonly ExpenseService _service;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Account _account;
    private readonly Category _expenseCategory;
    private readonly Category _incomeCategory;

    public ExpenseServiceTests()
    {
        _service = new ExpenseService(_expenseRepository, _accountRepository, _categoryRepository, _tagRepository);
        _account = new Account { Id = Guid.NewGuid(), UserId = _userId, Name = "Nubank" };
        _accountRepository.GetByIdAsync(_account.Id, _userId).Returns(_account);

        _expenseCategory = new Category { Id = Guid.NewGuid(), UserId = _userId, Name = "Mercado", Type = CategoryType.Expense };
        _incomeCategory = new Category { Id = Guid.NewGuid(), UserId = _userId, Name = "Salário", Type = CategoryType.Income };
        _categoryRepository.GetByIdAsync(_expenseCategory.Id, _userId).Returns(_expenseCategory);
        _categoryRepository.GetByIdAsync(_incomeCategory.Id, _userId).Returns(_incomeCategory);
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenAccountDoesNotBelongToTheUser()
    {
        var otherAccountId = Guid.NewGuid();
        _accountRepository.GetByIdAsync(otherAccountId, _userId).Returns((Account?)null);
        var request = new CreateExpenseRequest(otherAccountId, 50m, new DateOnly(2026, 6, 1), "Mercado");

        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));

        _expenseRepository.DidNotReceive().Add(Arg.Any<Expense>());
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenCategoryDoesNotBelongToTheUser()
    {
        var otherCategoryId = Guid.NewGuid();
        _categoryRepository.GetByIdAsync(otherCategoryId, _userId).Returns((Category?)null);
        var request = new CreateExpenseRequest(_account.Id, 50m, new DateOnly(2026, 6, 1), "Mercado", otherCategoryId);

        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenCategoryIsOfTypeIncome()
    {
        var request = new CreateExpenseRequest(_account.Id, 50m, new DateOnly(2026, 6, 1), "Mercado", _incomeCategory.Id);

        var ex = await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));

        Assert.Contains("Expense", ex.Message);
    }

    [Fact]
    public async Task CreateAsync_SavesCategory_WhenItIsAnExpenseCategory()
    {
        var request = new CreateExpenseRequest(_account.Id, 50m, new DateOnly(2026, 6, 1), "Mercado", _expenseCategory.Id);

        var result = await _service.CreateAsync(request, _userId);

        Assert.Equal(_expenseCategory.Id, result.CategoryId);
    }

    [Fact]
    public async Task UpdateByIdAsync_RemovesCategory_WhenNotInformed()
    {
        var expense = NewExpense();
        expense.CategoryId = _expenseCategory.Id;
        var request = new UpdateExpenseRequest(_account.Id, 20m, new DateOnly(2026, 6, 1), "Mercado");

        var result = await _service.UpdateByIdAsync(expense.Id, request, _userId);

        Assert.Null(result.CategoryId);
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
        Assert.Equal(new DateOnly(2026, 7, 10), expense.Date);
        Assert.NotNull(expense.UpdatedAt);
        // Same account: no need to check ownership again
        await _accountRepository.DidNotReceive().GetByIdAsync(_account.Id, _userId);
    }

    [Fact]
    public async Task GetAllByUserIdAsync_Throws_WhenFromIsLaterThanTo()
    {
        var filter = new TransactionFilter { From = new DateOnly(2026, 2, 1), To = new DateOnly(2026, 1, 1) };

        await Assert.ThrowsAsync<ArgumentException>(() => _service.GetAllByUserIdAsync(_userId, filter, new PaginationQuery()));

        await _expenseRepository.DidNotReceive().GetPagedByUserIdAsync(
            Arg.Any<Guid>(), Arg.Any<TransactionFilter>(), Arg.Any<int>(), Arg.Any<int>());
    }

    [Fact]
    public async Task GetAllByUserIdAsync_PassesFilterAndDefaultPaginationToRepository()
    {
        var filter = new TransactionFilter { From = new DateOnly(2026, 1, 1), To = new DateOnly(2026, 1, 31), AccountId = _account.Id };
        _expenseRepository.GetPagedByUserIdAsync(_userId, filter, 1, 20).Returns((new List<Expense>(), 0));

        var result = await _service.GetAllByUserIdAsync(_userId, filter, new PaginationQuery());

        Assert.Empty(result.Items);
        Assert.Equal(0, result.TotalPages);
        await _expenseRepository.Received(1).GetPagedByUserIdAsync(_userId, filter, 1, 20);
    }

    [Fact]
    public async Task GetAllByUserIdAsync_CalculatesTotalPages()
    {
        var filter = new TransactionFilter();
        var lastPage = new List<Expense>
        {
            new() { Id = Guid.NewGuid(), UserId = _userId, AccountId = _account.Id, Amount = 1m, Description = "a" },
            new() { Id = Guid.NewGuid(), UserId = _userId, AccountId = _account.Id, Amount = 2m, Description = "b" }
        };
        _expenseRepository.GetPagedByUserIdAsync(_userId, filter, 3, 20).Returns((lastPage, 42));

        var result = await _service.GetAllByUserIdAsync(_userId, filter, new PaginationQuery { Page = 3, PageSize = 20 });

        Assert.Equal(2, result.Items.Count);
        Assert.Equal(3, result.Page);
        Assert.Equal(42, result.TotalCount);
        Assert.Equal(3, result.TotalPages);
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

    // Mixed purchase: Monster (energético) + pão de queijo in one charge
    private Category NewExpenseCategory(string name)
    {
        var category = new Category { Id = Guid.NewGuid(), UserId = _userId, Name = name, Type = CategoryType.Expense };
        _categoryRepository.GetByIdAsync(category.Id, _userId).Returns(category);
        return category;
    }

    private List<ExpenseItemRequest> MixedItems(decimal first = 11.99m, decimal second = 8.50m) =>
    [
        new(NewExpenseCategory("Energético").Id, first, "Monster"),
        new(NewExpenseCategory("Pão de queijo").Id, second)
    ];

    [Fact]
    public async Task CreateAsync_SavesItems_WhenTheyAddUpToTheAmount()
    {
        var request = new CreateExpenseRequest(_account.Id, 20.49m, new DateOnly(2026, 6, 1), "Posto", null, MixedItems());

        var result = await _service.CreateAsync(request, _userId);

        Assert.Null(result.CategoryId);
        Assert.Equal(2, result.Items.Count);
        Assert.Equal("Monster", result.Items[0].Description);
        Assert.Null(result.Items[1].Description);
        _expenseRepository.Received(1).Add(Arg.Is<Expense>(e => e.Items.Count == 2 && e.Items.Sum(i => i.Amount) == 20.49m));
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenItemsDoNotAddUpToTheAmount()
    {
        var request = new CreateExpenseRequest(_account.Id, 25m, new DateOnly(2026, 6, 1), "Posto", null, MixedItems());

        var ex = await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));

        Assert.Equal("Items must add up to the expense amount (25.00); they add up to 20.49.", ex.Message);
        _expenseRepository.DidNotReceive().Add(Arg.Any<Expense>());
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenExpenseHasCategoryAndItems()
    {
        var request = new CreateExpenseRequest(_account.Id, 20.49m, new DateOnly(2026, 6, 1), "Posto", _expenseCategory.Id, MixedItems());

        var ex = await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));

        Assert.Contains("each item has one", ex.Message);
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenThereIsOnlyOneItem()
    {
        var items = new List<ExpenseItemRequest> { new(_expenseCategory.Id, 20m) };
        var request = new CreateExpenseRequest(_account.Id, 20m, new DateOnly(2026, 6, 1), "Posto", null, items);

        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenAnItemCategoryIsOfTypeIncome()
    {
        var items = new List<ExpenseItemRequest> { new(_expenseCategory.Id, 10m), new(_incomeCategory.Id, 10m) };
        var request = new CreateExpenseRequest(_account.Id, 20m, new DateOnly(2026, 6, 1), "Posto", null, items);

        var ex = await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));

        Assert.Contains("Expense", ex.Message);
    }

    [Fact]
    public async Task UpdateByIdAsync_KeepsItems_WhenNotInformed()
    {
        var expense = NewExpense();
        expense.Items.Add(new ExpenseItem { Amount = 12m, CategoryId = _expenseCategory.Id });
        expense.Items.Add(new ExpenseItem { Amount = 8m, CategoryId = _expenseCategory.Id });
        var request = new UpdateExpenseRequest(_account.Id, 20m, new DateOnly(2026, 6, 2), "Posto");

        var result = await _service.UpdateByIdAsync(expense.Id, request, _userId);

        Assert.Equal(2, result.Items.Count);
        Assert.Equal("Posto", expense.Description);
    }

    [Fact]
    public async Task UpdateByIdAsync_Throws_WhenKeptItemsNoLongerMatchTheAmount()
    {
        var expense = NewExpense();
        expense.Items.Add(new ExpenseItem { Amount = 12m, CategoryId = _expenseCategory.Id });
        expense.Items.Add(new ExpenseItem { Amount = 8m, CategoryId = _expenseCategory.Id });
        var request = new UpdateExpenseRequest(_account.Id, 30m, new DateOnly(2026, 6, 1), "Posto");

        await Assert.ThrowsAsync<ArgumentException>(() => _service.UpdateByIdAsync(expense.Id, request, _userId));

        Assert.Equal(20m, expense.Amount);
    }

    [Fact]
    public async Task UpdateByIdAsync_ReplacesItems_WhenInformed()
    {
        var expense = NewExpense();
        expense.Items.Add(new ExpenseItem { Amount = 20m, CategoryId = _expenseCategory.Id });
        var request = new UpdateExpenseRequest(_account.Id, 20.49m, new DateOnly(2026, 6, 1), "Posto", null, MixedItems());

        var result = await _service.UpdateByIdAsync(expense.Id, request, _userId);

        Assert.Equal(2, expense.Items.Count);
        Assert.Equal(20.49m, result.Items.Sum(i => i.Amount));
        _expenseRepository.Received(1).AddItems(Arg.Is<IEnumerable<ExpenseItem>>(items => items.Count() == 2));
        Assert.Equal("Monster", result.Items[0].Description);
    }

    [Fact]
    public async Task UpdateByIdAsync_RemovesItems_WhenEmptyListIsSent()
    {
        var expense = NewExpense();
        expense.Items.Add(new ExpenseItem { Amount = 12m, CategoryId = _expenseCategory.Id });
        expense.Items.Add(new ExpenseItem { Amount = 8m, CategoryId = _expenseCategory.Id });
        var request = new UpdateExpenseRequest(_account.Id, 20m, new DateOnly(2026, 6, 1), "Mercado", _expenseCategory.Id, []);

        var result = await _service.UpdateByIdAsync(expense.Id, request, _userId);

        Assert.Empty(expense.Items);
        Assert.Equal(_expenseCategory.Id, result.CategoryId);
    }

    [Fact]
    public async Task UpdateByIdAsync_Throws_WhenTheAmountIsLowerThanWhatWasRefunded()
    {
        var expense = NewExpense();
        expense.Refunds.Add(new Income { Id = Guid.NewGuid(), Amount = 15m });
        var request = new UpdateExpenseRequest(_account.Id, 14.99m, new DateOnly(2026, 6, 1), "Mercado");

        var ex = await Assert.ThrowsAsync<ArgumentException>(() => _service.UpdateByIdAsync(expense.Id, request, _userId));

        Assert.Contains("15.00", ex.Message);
        Assert.Equal(20m, expense.Amount);
    }

    [Fact]
    public async Task GetByIdAsync_SaysHowMuchWasRefunded()
    {
        var expense = NewExpense();
        expense.Refunds.Add(new Income { Id = Guid.NewGuid(), Amount = 5m });
        expense.Refunds.Add(new Income { Id = Guid.NewGuid(), Amount = 2.5m });

        var result = await _service.GetByIdAsync(expense.Id, _userId);

        Assert.Equal(7.5m, result!.RefundedAmount);
    }

    private Expense NewExpense()
    {
        var expense = new Expense
        {
            Id = Guid.NewGuid(), UserId = _userId, AccountId = _account.Id,
            Amount = 20m, Date = new DateOnly(2026, 6, 1), Description = "Mercado"
        };
        _expenseRepository.GetByIdAsync(expense.Id, _userId).Returns(expense);
        return expense;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task UpdateAndDelete_Throw_WhenTheExpenseIsAnInstallment(bool update)
    {
        var expense = new Expense
        {
            Id = Guid.NewGuid(), UserId = _userId, AccountId = _account.Id, Amount = 100m,
            Date = new DateOnly(2026, 12, 7), InstallmentId = Guid.NewGuid(), InstallmentNumber = 3,
        };
        _expenseRepository.GetByIdAsync(expense.Id, _userId).Returns(expense);

        var ex = await Assert.ThrowsAsync<ConflictException>(() => update
            ? _service.UpdateByIdAsync(expense.Id, new UpdateExpenseRequest(_account.Id, 50m, expense.Date, "GPU"), _userId)
            : _service.DeleteByIdAsync(expense.Id, _userId));

        Assert.Equal("This expense is an installment of a purchase; change the purchase instead.", ex.Message);
        Assert.Equal(100m, expense.Amount);
        _expenseRepository.DidNotReceive().Remove(Arg.Any<Expense>());
        await _expenseRepository.DidNotReceive().SaveChangesAsync();
    }

    [Fact]
    public async Task GetByIdAsync_SaysWhichInstallmentTheExpenseIs()
    {
        var installment = new Installment { Id = Guid.NewGuid(), Count = 6 };
        var expense = new Expense
        {
            Id = Guid.NewGuid(), UserId = _userId, AccountId = _account.Id, Amount = 100m,
            Date = new DateOnly(2026, 12, 7), InstallmentId = installment.Id, Installment = installment, InstallmentNumber = 4,
        };
        _expenseRepository.GetByIdAsync(expense.Id, _userId).Returns(expense);

        var result = await _service.GetByIdAsync(expense.Id, _userId);

        Assert.Equal(installment.Id, result!.InstallmentId);
        Assert.Equal(4, result.InstallmentNumber);
        Assert.Equal(6, result.InstallmentCount);
    }

    [Fact]
    public async Task CreateAsync_SavesTheTag_WhenItIsTheUsers()
    {
        var coca = new Tag { Id = Guid.NewGuid(), UserId = _userId, Name = "Coca" };
        _tagRepository.GetByIdAsync(coca.Id, _userId).Returns(coca);
        var request = new CreateExpenseRequest(
            _account.Id, 5m, new DateOnly(2026, 6, 1), "Coca", _expenseCategory.Id, null, coca.Id);

        var result = await _service.CreateAsync(request, _userId);

        Assert.Equal(coca.Id, result.TagId);
        _expenseRepository.Received(1).Add(Arg.Is<Expense>(e => e.TagId == coca.Id));
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenTheTagIsNotTheUsers()
    {
        var request = new CreateExpenseRequest(
            _account.Id, 5m, new DateOnly(2026, 6, 1), "Coca", _expenseCategory.Id, null, Guid.NewGuid());

        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));
        _expenseRepository.DidNotReceive().Add(Arg.Any<Expense>());
    }

    // On a mixed purchase the tags go on the items
    [Fact]
    public async Task CreateAsync_Throws_WhenAnExpenseWithItemsHasItsOwnTag()
    {
        var coca = new Tag { Id = Guid.NewGuid(), UserId = _userId, Name = "Coca" };
        _tagRepository.GetByIdAsync(coca.Id, _userId).Returns(coca);
        var items = new List<ExpenseItemRequest>
        {
            new(_expenseCategory.Id, 5m, null, coca.Id),
            new(_expenseCategory.Id, 10m)
        };
        var request = new CreateExpenseRequest(
            _account.Id, 15m, new DateOnly(2026, 6, 1), "Mercado", null, items, coca.Id);

        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));
    }

    [Fact]
    public async Task CreateAsync_SavesTheTagOfEachItem()
    {
        var coca = new Tag { Id = Guid.NewGuid(), UserId = _userId, Name = "Coca" };
        _tagRepository.GetByIdAsync(coca.Id, _userId).Returns(coca);
        var items = new List<ExpenseItemRequest>
        {
            new(_expenseCategory.Id, 5m, null, coca.Id),
            new(_expenseCategory.Id, 10m)
        };
        var request = new CreateExpenseRequest(_account.Id, 15m, new DateOnly(2026, 6, 1), "Mercado", null, items);

        var result = await _service.CreateAsync(request, _userId);

        Assert.Equal(coca.Id, result.Items[0].TagId);
        Assert.Null(result.Items[1].TagId);
    }

    [Fact]
    public async Task CreateAsync_SavesTheQuantity_AndDefaultsToOne()
    {
        var three = new CreateExpenseRequest(
            _account.Id, 5.75m, new DateOnly(2026, 6, 1), "Pão de queijo", _expenseCategory.Id, Quantity: 3);
        var none = new CreateExpenseRequest(_account.Id, 5m, new DateOnly(2026, 6, 1), "Coca", _expenseCategory.Id);

        Assert.Equal(3, (await _service.CreateAsync(three, _userId)).Quantity);
        Assert.Equal(1, (await _service.CreateAsync(none, _userId)).Quantity);
        _expenseRepository.Received(1).Add(Arg.Is<Expense>(e => e.Quantity == 3));
    }

    [Fact]
    public async Task CreateAsync_SavesTheQuantityOfEachItem()
    {
        var items = new List<ExpenseItemRequest>
        {
            new(_expenseCategory.Id, 9m, null, null, 2),
            new(_expenseCategory.Id, 6m)
        };
        var request = new CreateExpenseRequest(_account.Id, 15m, new DateOnly(2026, 6, 1), "Mercado", null, items);

        var result = await _service.CreateAsync(request, _userId);

        Assert.Equal(2, result.Items[0].Quantity);
        Assert.Equal(1, result.Items[1].Quantity);
    }

    // On a mixed purchase each item says how many
    [Fact]
    public async Task CreateAsync_Throws_WhenAnExpenseWithItemsHasItsOwnQuantity()
    {
        var request = new CreateExpenseRequest(
            _account.Id, 20.49m, new DateOnly(2026, 6, 1), "Posto", null, MixedItems(), Quantity: 2);

        var ex = await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request, _userId));

        Assert.Equal("An expense with items can't have its own quantity; each item has one.", ex.Message);
    }

    [Fact]
    public async Task UpdateByIdAsync_ChangesTheQuantity_AndEmptyGoesBackToOne()
    {
        var expense = NewExpense();

        await _service.UpdateByIdAsync(
            expense.Id, new UpdateExpenseRequest(_account.Id, 5.75m, new DateOnly(2026, 7, 10), "Pdq", Quantity: 3), _userId);
        Assert.Equal(3, expense.Quantity);

        await _service.UpdateByIdAsync(
            expense.Id, new UpdateExpenseRequest(_account.Id, 5.75m, new DateOnly(2026, 7, 10), "Pdq"), _userId);
        Assert.Equal(1, expense.Quantity);
    }
}
