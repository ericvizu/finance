using Finance.Enums;
using Finance.Features.Transactions;
using Finance.Shared;
using NSubstitute;

namespace Finance.Tests.Features.Transactions;

public class TransactionServiceTests
{
    private readonly ITransactionRepository _repository = Substitute.For<ITransactionRepository>();
    private readonly TransactionService _service;
    private readonly Guid _userId = Guid.NewGuid();

    public TransactionServiceTests()
    {
        _service = new TransactionService(_repository);
    }

    private static TransactionResponse Line(TransactionType type, decimal amount) =>
        new(Guid.NewGuid(), type, Guid.NewGuid(), "Nubank", null, null, amount, "Teste", new DateOnly(2026, 6, 5), DateTime.UtcNow, 0);

    [Fact]
    public async Task GetAllByUserIdAsync_Throws_WhenFromIsLaterThanTo()
    {
        var filter = new TransactionListFilter { From = new DateOnly(2026, 6, 30), To = new DateOnly(2026, 6, 1) };

        await Assert.ThrowsAsync<ArgumentException>(
            () => _service.GetAllByUserIdAsync(_userId, filter, new PaginationQuery()));

        await _repository.DidNotReceiveWithAnyArgs().GetPagedByUserIdAsync(default, default!, default, default);
    }

    [Fact]
    public async Task GetAllByUserIdAsync_PassesFiltersAndPageToTheRepository()
    {
        var filter = new TransactionListFilter { Type = TransactionType.Income, AccountId = Guid.NewGuid() };
        _repository.GetPagedByUserIdAsync(_userId, filter, 2, 10)
            .Returns((new List<TransactionResponse>(), 0));

        await _service.GetAllByUserIdAsync(_userId, filter, new PaginationQuery { Page = 2, PageSize = 10 });

        await _repository.Received(1).GetPagedByUserIdAsync(_userId, filter, 2, 10);
    }

    [Fact]
    public async Task GetAllByUserIdAsync_ReturnsThePageWithTheTotalOfPages()
    {
        var items = new List<TransactionResponse> { Line(TransactionType.Expense, 99.65m), Line(TransactionType.Income, 3000m) };
        var filter = new TransactionListFilter();
        _repository.GetPagedByUserIdAsync(_userId, filter, 1, 2).Returns((items, 5));

        var result = await _service.GetAllByUserIdAsync(_userId, filter, new PaginationQuery { Page = 1, PageSize = 2 });

        Assert.Equal(items, result.Items);
        Assert.Equal(1, result.Page);
        Assert.Equal(2, result.PageSize);
        Assert.Equal(5, result.TotalCount);
        Assert.Equal(3, result.TotalPages);
    }

    [Fact]
    public async Task GetTotalByUserIdAsync_Throws_WhenFromIsLaterThanTo()
    {
        var filter = new TransactionListFilter { From = new DateOnly(2026, 6, 30), To = new DateOnly(2026, 6, 1) };

        await Assert.ThrowsAsync<ArgumentException>(() => _service.GetTotalByUserIdAsync(_userId, filter));

        await _repository.DidNotReceiveWithAnyArgs().GetTotalByUserIdAsync(default, default!);
    }

    [Fact]
    public async Task GetTotalByUserIdAsync_ReturnsTheSumsOfTheFilters()
    {
        var filter = new TransactionListFilter { AccountId = Guid.NewGuid() };
        var total = new TransactionTotalResponse(0m, 482.64m, 0m, 0m, -482.64m, 3);
        _repository.GetTotalByUserIdAsync(_userId, filter).Returns(total);

        var result = await _service.GetTotalByUserIdAsync(_userId, filter);

        Assert.Same(total, result);
    }
}
