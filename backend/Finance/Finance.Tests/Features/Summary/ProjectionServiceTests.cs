using Finance.Entities;
using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Features.Invoices;
using Finance.Features.Payslips;
using Finance.Features.RecurringExpenses;
using Finance.Features.RecurringIncomes;
using Finance.Features.Salaries;
using Finance.Features.Summary;
using Finance.Tests.Features.RecurringIncomes;
using NSubstitute;

namespace Finance.Tests.Features.Summary;

public class ProjectionServiceTests
{
    private readonly ISummaryService _summaryService = Substitute.For<ISummaryService>();
    private readonly IRecurringIncomeRepository _incomeRepository = Substitute.For<IRecurringIncomeRepository>();
    private readonly IRecurringExpenseRepository _expenseRepository = Substitute.For<IRecurringExpenseRepository>();
    private readonly ISalaryRepository _salaryRepository = Substitute.For<ISalaryRepository>();
    private readonly IPayslipRepository _payslipRepository = Substitute.For<IPayslipRepository>();
    private readonly IAccountRepository _accountRepository = Substitute.For<IAccountRepository>();
    private readonly IInvoicePeriodService _invoicePeriodService = Substitute.For<IInvoicePeriodService>();
    private readonly ProjectionService _service;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Account _picpay = new() { Id = Guid.NewGuid(), Name = "Picpay", Type = AccountType.Bank };
    private readonly Account _mae = new() { Id = Guid.NewGuid(), Name = "Mãe", Type = AccountType.Person };
    private readonly Salary _salary = new()
    {
        Id = Guid.NewGuid(), Name = "CLT", GrossAmount = 5000m, NetAmount = 4000m, StartDate = new DateOnly(2025, 3, 1),
    };

    public ProjectionServiceTests()
    {
        // 08/12/2026 in Brasília: the projection starts in January 2027
        _service = new ProjectionService(_summaryService, _incomeRepository, _expenseRepository, _salaryRepository,
            _payslipRepository, _accountRepository, _invoicePeriodService, new FixedTimeProvider(new DateTime(2026, 12, 8, 15, 0, 0)));
        _accountRepository.GetAllByUserIdAsync(_userId, AccountType.Person).Returns([_mae]);
        _invoicePeriodService.GetCalendarAsync(_userId).Returns(InvoiceCalendar.Empty);
        _salaryRepository.GetByIdAsync(_salary.Id, _userId).Returns(_salary);
        _incomeRepository.GetAllByUserIdAsync(_userId).Returns([]);
        _expenseRepository.GetAllByUserIdAsync(_userId).Returns([]);
        _payslipRepository.GetOpenAdvancesAsync(_userId, 2027, 1).Returns([]);
        _summaryService.GetMonthlyAsync(_userId, default, default)
            .ReturnsForAnyArgs(c => Monthly((int)c[1], (int)c[2], 0m, 0m));
    }

    private static MonthlySummaryResponse Monthly(int year, int month, decimal income, decimal expense) =>
        new(year, month, income, expense, 0m, income - expense, [], [], [], [], []);

    private static DateOnly M(int year, int month) => new(year, month, 1);

    [Fact]
    public async Task GetAsync_AddsTheFixedExpensesAndIncomesStillToCome_ToWhatIsRegistered()
    {
        _expenseRepository.GetAllByUserIdAsync(_userId).Returns([
            new RecurringExpense { Amount = 1200m, AccountId = _picpay.Id, StartMonth = M(2026, 1), LastGeneratedMonth = M(2026, 12) },
            // ends in February: only two months
            new RecurringExpense { Amount = 100m, AccountId = _picpay.Id, StartMonth = M(2026, 6), EndMonth = M(2027, 2) },
            // already generated for January (dated ahead)
            new RecurringExpense { Amount = 50m, AccountId = _picpay.Id, StartMonth = M(2026, 6), LastGeneratedMonth = M(2027, 1) },
        ]);
        _incomeRepository.GetAllByUserIdAsync(_userId).Returns([
            new RecurringIncome { Amount = 300m, AccountId = _picpay.Id, StartMonth = M(2027, 2) },
            // her paying you back: deducts from the expenses
            new RecurringIncome { Amount = 200m, AccountId = _mae.Id, StartMonth = M(2026, 1) },
        ]);
        // an installment of a purchase already in January
        _summaryService.GetMonthlyAsync(_userId, 2027, 1).Returns(Monthly(2027, 1, 0m, 250m));

        var result = await _service.GetAsync(_userId, 3);

        Assert.Equal([(2027, 1), (2027, 2), (2027, 3)], result.Months.Select(m => (m.Year, m.Month)));
        var january = result.Months[0];
        Assert.Equal((0m, 250m), (january.RegisteredIncome, january.RegisteredExpense));
        Assert.Equal(0m, january.RecurringIncome);
        Assert.Equal(1100m, january.RecurringExpense); // 1200 + 100 - 200
        Assert.Equal((0m, 1350m, -1350m), (january.Income, january.Expense, january.Remaining));
        var february = result.Months[1];
        Assert.Equal((300m, 1150m), (february.RecurringIncome, february.RecurringExpense)); // 1200 + 100 + 50 - 200
        var march = result.Months[2];
        Assert.Equal(1050m, march.RecurringExpense); // 1200 + 50 - 200
        Assert.Equal(-1350m - 850m - 750m, march.Accumulated); // 300 - 1050 in March
        Assert.Equal(march.Accumulated, result.TotalRemaining);
    }

    [Fact]
    public async Task GetAsync_PutsAFixedExpenseOnACard_InTheInvoiceMonthOfItsDate()
    {
        // A card due on the 5th, closing 7 days before: day 29 is already in the next invoice. December's (29/12)
        // is registered and counts in January; January's (29/01) counts in February
        var card = Guid.NewGuid();
        _invoicePeriodService.GetCalendarAsync(_userId)
            .Returns(new InvoiceCalendar([new InvoiceCalendar.Card(card, 5, 7, [])]));
        _expenseRepository.GetAllByUserIdAsync(_userId).Returns([
            new RecurringExpense { Amount = 40m, AccountId = card, DayOfMonth = 29, StartMonth = M(2026, 1), LastGeneratedMonth = M(2026, 12) },
            // day 10 stays in its own month's invoice
            new RecurringExpense { Amount = 5m, AccountId = card, DayOfMonth = 10, StartMonth = M(2026, 1), LastGeneratedMonth = M(2026, 12) },
        ]);

        var result = await _service.GetAsync(_userId, 3);

        Assert.Equal([5m, 45m, 45m], result.Months.Select(m => m.RecurringExpense));
    }

    [Fact]
    public async Task GetAsync_ProjectsTheSalaryNet_FromTheGrossAndTheDeductionsOfTheLastPayslip()
    {
        _incomeRepository.GetAllByUserIdAsync(_userId).Returns([
            new RecurringIncome { SalaryId = _salary.Id, AccountId = _picpay.Id, StartMonth = M(2025, 3), LastGeneratedMonth = M(2026, 12) },
        ]);
        _payslipRepository.GetPreviousAsync(_salary.Id, 2027, 1, _userId).Returns(new Payslip
        {
            SalaryId = _salary.Id, Year = 2026, Month = 12, GrossAmount = 5000m,
            Items =
            [
                new PayslipItem { Type = PayslipItemType.Deduction, Amount = 550m },
                new PayslipItem { Type = PayslipItemType.Deduction, Amount = 300m },
                new PayslipItem { Type = PayslipItemType.Earning, Amount = 1666.67m }, // 1/3 of vacation: doesn't repeat
            ],
        });
        // February was registered ahead: its income is already in the month
        _payslipRepository.ExistsForMonthAsync(_salary.Id, 2027, 2).Returns(true);

        var result = await _service.GetAsync(_userId, 3);

        Assert.Equal([4150m, 0m, 4150m], result.Months.Select(m => m.Salary));
        Assert.Equal(4150m, result.Months[0].Income);
    }

    [Fact]
    public async Task GetAsync_UsesTheSalaryNet_BeforeTheFirstPayslip_AndStopsWhenTheSalaryEnds()
    {
        _salary.EndDate = new DateOnly(2027, 2, 15);
        _incomeRepository.GetAllByUserIdAsync(_userId).Returns([
            new RecurringIncome { SalaryId = _salary.Id, AccountId = _picpay.Id, StartMonth = M(2027, 1) },
        ]);

        var result = await _service.GetAsync(_userId, 3);

        Assert.Equal([4000m, 4000m, 0m], result.Months.Select(m => m.Salary));
    }

    [Fact]
    public async Task GetAsync_DiscountsTheOpenAdvances_InTheirInstallments()
    {
        _incomeRepository.GetAllByUserIdAsync(_userId).Returns([
            new RecurringIncome { SalaryId = _salary.Id, AccountId = _picpay.Id, StartMonth = M(2027, 1) },
        ]);
        // 1000.00 of vacation advance in 3 installments, one already paid (333.33): 666.67 left, 333.34 (rounded up) then 333.33
        var advance = new PayslipItem
        {
            Type = PayslipItemType.Advance, Amount = 1000m, InstallmentCount = 3,
            Repayments = [new PayslipItem { Type = PayslipItemType.AdvanceRepayment, Amount = 333.33m }],
        };
        _payslipRepository.GetOpenAdvancesAsync(_userId, 2027, 1).Returns([advance]);

        var result = await _service.GetAsync(_userId, 3);

        Assert.Equal([3666.66m, 3666.67m, 4000m], result.Months.Select(m => m.Salary));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(25)]
    public async Task GetAsync_Throws_WhenMonthsIsOutOfRange(int months)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _service.GetAsync(_userId, months));
    }
}
