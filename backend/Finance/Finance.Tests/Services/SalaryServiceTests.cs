using Finance.DTOs.Salary;
using Finance.Entities;
using Finance.Exceptions;
using Finance.Interfaces;
using Finance.Services;
using NSubstitute;

namespace Finance.Tests.Services;

public class SalaryServiceTests
{
    private readonly ISalaryRepository _repository = Substitute.For<ISalaryRepository>();
    private readonly SalaryService _service;
    private readonly Guid _userId = Guid.NewGuid();

    public SalaryServiceTests()
    {
        _service = new SalaryService(_repository);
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
