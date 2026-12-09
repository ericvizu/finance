using Finance.Entities;
using Finance.Enums;
using Finance.Features.Accounts;
using Finance.Features.Categories;
using Finance.Features.Expenses;
using Finance.Features.Incomes;
using Finance.Features.Invoices;
using Finance.Features.Summary;
using NSubstitute;

namespace Finance.Tests.Features.Summary;

public class SummaryServiceTests
{
    private readonly IExpenseRepository _expenseRepository = Substitute.For<IExpenseRepository>();
    private readonly IIncomeRepository _incomeRepository = Substitute.For<IIncomeRepository>();
    private readonly IAccountRepository _accountRepository = Substitute.For<IAccountRepository>();
    private readonly ICategoryRepository _categoryRepository = Substitute.For<ICategoryRepository>();
    private readonly IInvoicePeriodService _invoicePeriodService = Substitute.For<IInvoicePeriodService>();
    private readonly SummaryService _service;
    private readonly Guid _userId = Guid.NewGuid();

    private readonly Account _nubank = new() { Id = Guid.NewGuid(), Name = "Nubank", Type = AccountType.CreditCard };
    private readonly Account _picpay = new() { Id = Guid.NewGuid(), Name = "Picpay", Type = AccountType.Bank };
    private readonly Account _mae = new() { Id = Guid.NewGuid(), Name = "Mãe", Type = AccountType.Person };
    private readonly Category _comida = new() { Id = Guid.NewGuid(), Name = "Comida", Type = CategoryType.Expense, Color = "#e5484d" };
    private readonly Category _mercado;
    private readonly Category _paoDeQueijo;
    private readonly Category _transporte = new() { Id = Guid.NewGuid(), Name = "Transporte", Type = CategoryType.Expense };
    private readonly Category _salario = new() { Id = Guid.NewGuid(), Name = "Salário", Type = CategoryType.Income };

    public SummaryServiceTests()
    {
        _mercado = new Category { Id = Guid.NewGuid(), Name = "Mercado", Type = CategoryType.Expense, ParentId = _comida.Id };
        _paoDeQueijo = new Category { Id = Guid.NewGuid(), Name = "Pão de queijo", Type = CategoryType.Expense, ParentId = _comida.Id };
        _accountRepository.GetAllByUserIdAsync(_userId).Returns([_nubank, _picpay, _mae]);
        _categoryRepository.GetAllByUserIdAsync(_userId).Returns([_comida, _mercado, _paoDeQueijo, _transporte, _salario]);
        _invoicePeriodService.GetCalendarAsync(_userId).Returns(InvoiceCalendar.Empty);
        _service = new SummaryService(
            _expenseRepository, _incomeRepository, _accountRepository, _categoryRepository, _invoicePeriodService);
    }

    private static MonthScope Scope(DateOnly from, DateOnly to) => Arg.Is<MonthScope>(s => s.From == from && s.To == to);

    // Nubank due on the 12th, closing 7 days before: its December invoice goes from 05/12 to 04/01
    [Fact]
    public async Task GetMonthlyAsync_CountsACardByItsInvoiceOfTheMonth()
    {
        Totals([new(_nubank.Id, _mercado.Id, 243.99m, 1)], []);
        _invoicePeriodService.GetCalendarAsync(_userId)
            .Returns(new InvoiceCalendar([new InvoiceCalendar.Card(_nubank.Id, 12, 7, [])]));

        var result = await _service.GetMonthlyAsync(_userId, 2026, 12);

        await _expenseRepository.Received(1).GetTotalsAsync(_userId, Arg.Is<MonthScope>(s =>
            s.From == new DateOnly(2026, 12, 1) && s.To == new DateOnly(2026, 12, 31) && s.IsCard(_nubank.Id)
            && s.Periods.Single() == new CardPeriod(_nubank.Id, new DateOnly(2026, 12, 5), new DateOnly(2027, 1, 4))));
        var nubank = Assert.Single(result.Accounts);
        Assert.Equal((new DateOnly(2026, 12, 5), new DateOnly(2027, 1, 4)), (nubank.PeriodFrom!.Value, nubank.PeriodTo!.Value));
    }

    private void Totals(IReadOnlyList<SummaryRow> expenses, IReadOnlyList<SummaryRow> incomes)
    {
        _expenseRepository.GetTotalsAsync(_userId, default!).ReturnsForAnyArgs(expenses);
        _incomeRepository.GetTotalsAsync(_userId, default!).ReturnsForAnyArgs(incomes);
        _incomeRepository.GetRefundsAsync(_userId, default!).ReturnsForAnyArgs([]);
        _accountRepository.GetPeopleLedgerAsync(_userId, default, default).ReturnsForAnyArgs([]);
    }

    private void Refunds(IReadOnlyList<RefundRow> refunds) =>
        _incomeRepository.GetRefundsAsync(_userId, default!).ReturnsForAnyArgs(refunds);

    [Fact]
    public async Task GetMonthlyAsync_RefundsDeductFromTheExpenses_NotIncome()
    {
        Totals(
            [new(_nubank.Id, _mercado.Id, 100m, 2), new(_nubank.Id, _transporte.Id, 50m, 1)],
            [new(_picpay.Id, _salario.Id, 3000m, 1)]);
        Refunds([new RefundRow(_nubank.Id, 30m, 60m, _mercado.Id, [])]);

        var result = await _service.GetMonthlyAsync(_userId, 2026, 12);

        Assert.Equal(3000m, result.TotalIncome);
        Assert.Equal(120m, result.TotalExpense); // 150 - 30
        Assert.Equal(2880m, result.Remaining);
        Assert.Equal(120m, result.Accounts.Single(a => a.AccountId == _nubank.Id).Expense);
        var mercado = result.ExpenseCategories.Single(c => c.CategoryId == _mercado.Id);
        Assert.Equal((70m, 2), (mercado.Total, mercado.Count));
        Assert.Equal(70m, result.ExpenseGroups.Single(g => g.CategoryId == _comida.Id).Total);
        Assert.Single(result.IncomeCategories);
    }

    [Fact]
    public async Task GetMonthlyAsync_RefundOfAMixedPurchase_DeductsFromEachItemInProportion()
    {
        Totals([new(_nubank.Id, _mercado.Id, 60m, 1), new(_nubank.Id, _transporte.Id, 40m, 1)], []);
        // 10.00 of a 30.00 purchase split 20 (Mercado) + 10 (Transporte): 6.67 + 3.33
        Refunds([new RefundRow(_nubank.Id, 10m, 30m, null, [new(_mercado.Id, 20m), new(_transporte.Id, 10m)])]);

        var result = await _service.GetMonthlyAsync(_userId, 2026, 12);

        Assert.Equal(90m, result.TotalExpense);
        Assert.Equal(53.33m, result.ExpenseCategories.Single(c => c.CategoryId == _mercado.Id).Total);
        Assert.Equal(36.67m, result.ExpenseCategories.Single(c => c.CategoryId == _transporte.Id).Total);
    }

    [Fact]
    public async Task GetYearlyAsync_CountsACardByItsInvoiceOfEachMonth()
    {
        Totals([], []);
        _invoicePeriodService.GetCalendarAsync(_userId)
            .Returns(new InvoiceCalendar([new InvoiceCalendar.Card(_nubank.Id, 12, 7, [])]));

        await _service.GetYearlyAsync(_userId, 2026);

        await _invoicePeriodService.Received(1).GetCalendarAsync(_userId);
        await _expenseRepository.Received(1).GetTotalsAsync(_userId, Arg.Is<MonthScope>(s =>
            s.From == new DateOnly(2026, 12, 1)
            && s.Periods.Single() == new CardPeriod(_nubank.Id, new DateOnly(2026, 12, 5), new DateOnly(2027, 1, 4))));
        await _expenseRepository.Received(1).GetTotalsAsync(_userId, Arg.Is<MonthScope>(s =>
            s.From == new DateOnly(2026, 1, 1)
            && s.Periods.Single() == new CardPeriod(_nubank.Id, new DateOnly(2026, 1, 5), new DateOnly(2026, 2, 4))));
    }

    [Fact]
    public async Task GetYearlyAsync_RefundsDeductInTheMonthTheyCameBack()
    {
        Totals([], []);
        MonthTotals(2026, 3, [new(_nubank.Id, _mercado.Id, 100m, 1)], []);
        _incomeRepository.GetRefundsAsync(_userId, Scope(new DateOnly(2026, 4, 1), new DateOnly(2026, 4, 30)))
            .Returns([new RefundRow(_nubank.Id, 25m, 100m, _mercado.Id, [])]);

        var result = await _service.GetYearlyAsync(_userId, 2026);

        Assert.Equal(100m, result.Months[2].Expense);
        Assert.Equal(-25m, result.Months[3].Expense);
        Assert.Equal(75m, result.TotalExpense);
        var comida = Assert.Single(result.ExpenseGroups);
        Assert.Equal((100m, -25m, 75m), (comida.Months[2], comida.Months[3], comida.Total));
    }

    [Theory]
    [InlineData(2026, 12, "2026-12-01", "2026-12-31")]
    [InlineData(2028, 2, "2028-02-01", "2028-02-29")]
    public async Task GetMonthlyAsync_AsksForTheWholeMonth(int year, int month, string from, string to)
    {
        Totals([], []);

        await _service.GetMonthlyAsync(_userId, year, month);

        await _expenseRepository.Received(1).GetTotalsAsync(_userId, Scope(DateOnly.Parse(from), DateOnly.Parse(to)));
        await _incomeRepository.Received(1).GetTotalsAsync(_userId, Scope(DateOnly.Parse(from), DateOnly.Parse(to)));
    }

    [Theory]
    [InlineData(2026, 0)]
    [InlineData(2026, 13)]
    [InlineData(1999, 5)]
    public async Task GetMonthlyAsync_Throws_WhenTheMonthIsInvalid(int year, int month)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _service.GetMonthlyAsync(_userId, year, month));
    }

    [Fact]
    public async Task GetMonthlyAsync_ReturnsZeros_WhenTheMonthIsEmpty()
    {
        Totals([], []);

        var result = await _service.GetMonthlyAsync(_userId, 2026, 12);

        Assert.Equal(0, result.TotalIncome);
        Assert.Equal(0, result.TotalExpense);
        Assert.Equal(0, result.Remaining);
        Assert.Empty(result.Accounts);
        Assert.Empty(result.ExpenseCategories);
        Assert.Empty(result.ExpenseGroups);
    }

    [Fact]
    public async Task GetMonthlyAsync_IncomeInPersonAccountDeductsFromExpenses()
    {
        Totals(
            [new(_nubank.Id, _mercado.Id, 100m, 3), new(_mae.Id, _mercado.Id, 40m, 1)],
            [new(_picpay.Id, _salario.Id, 3000m, 1), new(_mae.Id, _salario.Id, 15m, 1)]);

        var result = await _service.GetMonthlyAsync(_userId, 2026, 12);

        Assert.Equal(3000m, result.TotalIncome);
        Assert.Equal(15m, result.PeopleDeduction);
        Assert.Equal(125m, result.TotalExpense); // 100 + 40 - 15
        Assert.Equal(2875m, result.Remaining);
        var salario = Assert.Single(result.IncomeCategories);
        Assert.Equal(3000m, salario.Total); // the income in Mãe's account is not income
    }

    [Fact]
    public async Task GetMonthlyAsync_TotalsByAccount_TheOnesThatSpentMostFirst()
    {
        Totals(
            [new(_picpay.Id, _mercado.Id, 30m, 2), new(_nubank.Id, _mercado.Id, 50m, 1), new(_nubank.Id, null, 20m, 1)],
            [new(_picpay.Id, _salario.Id, 3000m, 1)]);

        var result = await _service.GetMonthlyAsync(_userId, 2026, 12);

        Assert.Equal(["Nubank", "Picpay"], result.Accounts.Select(a => a.Name));
        Assert.Equal(70m, result.Accounts[0].Expense);
        Assert.Equal(AccountType.CreditCard, result.Accounts[0].Type);
        Assert.Equal(3000m, result.Accounts[1].Income);
        Assert.Equal(30m, result.Accounts[1].Expense);
        Assert.DoesNotContain(result.Accounts, a => a.AccountId == _mae.Id); // no movement this month
    }

    [Fact]
    public async Task GetMonthlyAsync_JoinsTheSameCategoryFromDifferentAccounts()
    {
        Totals(
            [new(_nubank.Id, _mercado.Id, 50m, 2), new(_picpay.Id, _mercado.Id, 25.5m, 1), new(_picpay.Id, null, 80m, 1)],
            []);

        var result = await _service.GetMonthlyAsync(_userId, 2026, 12);

        Assert.Equal(2, result.ExpenseCategories.Count);
        var withoutCategory = result.ExpenseCategories[0];
        Assert.Null(withoutCategory.CategoryId);
        Assert.Null(withoutCategory.Name);
        Assert.Equal(80m, withoutCategory.Total);
        var mercado = result.ExpenseCategories[1];
        Assert.Equal("Mercado", mercado.Name);
        Assert.Equal(_comida.Id, mercado.ParentId);
        Assert.Equal(75.5m, mercado.Total);
        Assert.Equal(3, mercado.Count);
    }

    [Fact]
    public async Task GetMonthlyAsync_AddsTheSubcategoriesUpUnderTheirGroup()
    {
        Totals(
            [
                new(_nubank.Id, _mercado.Id, 50m, 2), new(_picpay.Id, _paoDeQueijo.Id, 12m, 3),
                new(_picpay.Id, _comida.Id, 8m, 1), new(_nubank.Id, _transporte.Id, 100m, 1), new(_picpay.Id, null, 5m, 1)
            ],
            [new(_picpay.Id, _salario.Id, 3000m, 1)]);

        var result = await _service.GetMonthlyAsync(_userId, 2026, 12);

        // Transporte has no subcategories: a group of itself, and the biggest
        Assert.Equal([_transporte.Id, _comida.Id, null], result.ExpenseGroups.Select(g => g.CategoryId));
        var comida = result.ExpenseGroups[1];
        Assert.Equal("Comida", comida.Name);
        Assert.Equal("#e5484d", comida.Color);
        Assert.Equal(70m, comida.Total); // 50 + 12 + 8 straight into the group
        Assert.Equal(6, comida.Count);
        Assert.Equal([_mercado.Id, _paoDeQueijo.Id, _comida.Id], comida.Categories.Select(c => c.CategoryId));
        var withoutCategory = result.ExpenseGroups[2];
        Assert.Null(withoutCategory.Name);
        Assert.Equal(5m, withoutCategory.Total);
        Assert.Equal(result.ExpenseCategories.Sum(c => c.Total), result.ExpenseGroups.Sum(g => g.Total));
        var salario = Assert.Single(result.IncomeGroups);
        Assert.Equal((_salario.Id, 3000m), (salario.CategoryId, salario.Total));
    }

    [Fact]
    public async Task GetPeopleBalanceAsync_PaidForYouMinusYouPaid_ForEachPerson()
    {
        var tia = new Account { Id = Guid.NewGuid(), Name = "Tia", Type = AccountType.Person };
        var vo = new Account { Id = Guid.NewGuid(), Name = "Vó", Type = AccountType.Person };
        _accountRepository.GetAllByUserIdAsync(_userId, AccountType.Person).Returns([_mae, tia, vo]);
        Totals(
            [new(_mae.Id, _mercado.Id, 40m, 2), new(_mae.Id, null, 10m, 1), new(tia.Id, _mercado.Id, 5m, 1), new(_nubank.Id, _mercado.Id, 999m, 9)],
            [new(_mae.Id, _salario.Id, 15m, 1), new(tia.Id, _salario.Id, 30m, 2), new(_picpay.Id, _salario.Id, 3000m, 1)]);

        var result = await _service.GetPeopleBalanceAsync(_userId, 2026, 12);

        Assert.Equal(["Mãe", "Tia", "Vó"], result.People.Select(p => p.Name));
        var mae = result.People[0];
        Assert.Equal(50m, mae.PaidForYou);
        Assert.Equal(3, mae.PaidForYouCount);
        Assert.Equal(15m, mae.YouPaid);
        Assert.Equal(1, mae.YouPaidCount);
        Assert.Equal(35m, mae.Balance); // you send her 35
        Assert.Equal(-25m, result.People[1].Balance); // Tia owes you 25
        Assert.Equal(0m, result.People[2].Balance); // nothing this month, still listed
        Assert.Equal(10m, result.Total);
        Assert.Equal(2026, result.Year);
        Assert.Equal(12, result.Month);
    }

    [Fact]
    public async Task GetPeopleBalanceAsync_PendingAddsPreviousMonthsAndTakesOutThePixOfTheMonth()
    {
        var tia = new Account { Id = Guid.NewGuid(), Name = "Tia", Type = AccountType.Person, PixKey = "tia@email.com" };
        _accountRepository.GetAllByUserIdAsync(_userId, AccountType.Person).Returns([_mae, tia]);
        Totals([new(_mae.Id, _mercado.Id, 50m, 2)], [new(tia.Id, _salario.Id, 30m, 1)]);
        // Mãe: you owed her 20 from before and sent her a pix of 60 this month; Tia: settled before, sent you 10
        _accountRepository.GetPeopleLedgerAsync(_userId, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31))
            .Returns([new(_mae.Id, 20m, 60m, 0m), new(tia.Id, 0m, 0m, 10m)]);

        var result = await _service.GetPeopleBalanceAsync(_userId, 2026, 12);

        var tiaLine = result.People[0]; // the biggest pending first
        Assert.Equal("Tia", tiaLine.Name);
        Assert.Equal(-30m, tiaLine.Balance);
        Assert.Equal(-10m, tiaLine.Settled);
        Assert.Equal(-20m, tiaLine.Pending); // she still owes you 20
        Assert.Equal("tia@email.com", tiaLine.PixKey);
        var mae = result.People[1];
        Assert.Equal(50m, mae.Balance);
        Assert.Equal(20m, mae.CarriedOver);
        Assert.Equal(60m, mae.Settled);
        Assert.Equal(10m, mae.Pending); // you still owe her 10
        Assert.Equal(20m, result.Total);
        Assert.Equal(-10m, result.TotalPending);
    }

    [Fact]
    public async Task GetPeopleBalanceAsync_AsksForTheWholeMonth()
    {
        _accountRepository.GetAllByUserIdAsync(_userId, AccountType.Person).Returns([]);
        Totals([], []);

        var result = await _service.GetPeopleBalanceAsync(_userId, 2026, 2);

        Assert.Empty(result.People);
        Assert.Equal(0m, result.Total);
        await _expenseRepository.Received(1).GetTotalsAsync(_userId, Scope(new DateOnly(2026, 2, 1), new DateOnly(2026, 2, 28)));
    }

    [Fact]
    public async Task GetPeopleBalanceAsync_Throws_WhenTheMonthIsInvalid()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _service.GetPeopleBalanceAsync(_userId, 2026, 13));
    }

    private void MonthTotals(int year, int month, IReadOnlyList<SummaryRow> expenses, IReadOnlyList<SummaryRow> incomes)
    {
        var from = new DateOnly(year, month, 1);
        var to = from.AddMonths(1).AddDays(-1);
        _expenseRepository.GetTotalsAsync(_userId, Scope(from, to)).Returns(expenses);
        _incomeRepository.GetTotalsAsync(_userId, Scope(from, to)).Returns(incomes);
    }

    [Fact]
    public async Task GetYearlyAsync_HasTheTwelveMonths_WithZerosWhenNothingHappened()
    {
        Totals([], []);

        var result = await _service.GetYearlyAsync(_userId, 2026);

        Assert.Equal(Enumerable.Range(1, 12), result.Months.Select(m => m.Month));
        Assert.All(result.Months, m => Assert.Equal(0m, m.Expense));
        Assert.Empty(result.Accounts);
        Assert.Equal(0m, result.Remaining);
    }

    [Fact]
    public async Task GetYearlyAsync_EachMonthFollowsTheMonthlyRules_AndTheYearAddsThemUp()
    {
        Totals([], []);
        MonthTotals(2026, 3,
            [new(_nubank.Id, _mercado.Id, 100m, 3), new(_mae.Id, _mercado.Id, 40m, 1)],
            [new(_picpay.Id, _salario.Id, 3000m, 1), new(_mae.Id, _salario.Id, 15m, 1)]);
        MonthTotals(2026, 7,
            [new(_nubank.Id, _mercado.Id, 30m, 1), new(_nubank.Id, null, 20m, 1), new(_picpay.Id, _mercado.Id, 20m, 1)],
            []);

        var result = await _service.GetYearlyAsync(_userId, 2026);

        var march = result.Months[2];
        Assert.Equal(3000m, march.Income);
        Assert.Equal(15m, march.PeopleDeduction);
        Assert.Equal(125m, march.Expense); // 100 + 40 - 15
        Assert.Equal(2875m, march.Remaining);
        Assert.Equal([(_nubank.Id, 100m), (_mae.Id, 40m)], march.Accounts.Select(a => (a.AccountId, a.Expense)));

        var july = result.Months[6];
        Assert.Equal(70m, july.Expense);
        Assert.Equal(-70m, july.Remaining);
        Assert.Equal(50m, july.Accounts.Single(a => a.AccountId == _nubank.Id).Expense);

        Assert.Equal(["Nubank", "Mãe", "Picpay"], result.Accounts.Select(a => a.Name));
        Assert.Equal(150m, result.Accounts[0].Expense);
        Assert.Equal(AccountType.Person, result.Accounts[1].Type);
        Assert.Equal(3000m, result.TotalIncome);
        Assert.Equal(195m, result.TotalExpense);
        Assert.Equal(15m, result.PeopleDeduction);
        Assert.Equal(2805m, result.Remaining);
    }

    [Fact]
    public async Task GetYearlyAsync_ExpensesByGroup_MonthByMonth()
    {
        Totals([], []);
        MonthTotals(2026, 3,
            [new(_nubank.Id, _mercado.Id, 100m, 3), new(_mae.Id, _mercado.Id, 40m, 1), new(_picpay.Id, _transporte.Id, 30m, 1)],
            [new(_mae.Id, _salario.Id, 15m, 1)]);
        MonthTotals(2026, 7,
            [new(_nubank.Id, _paoDeQueijo.Id, 20m, 2), new(_nubank.Id, _comida.Id, 5m, 1), new(_picpay.Id, null, 10m, 1)],
            []);

        var result = await _service.GetYearlyAsync(_userId, 2026);

        Assert.Equal([_comida.Id, _transporte.Id, null], result.ExpenseGroups.Select(g => g.CategoryId));
        var comida = result.ExpenseGroups[0];
        Assert.Equal(("Comida", "#e5484d", 165m), (comida.Name, comida.Color, comida.Total));
        Assert.Equal(12, comida.Months.Count);
        Assert.Equal(140m, comida.Months[2]); // Mercado in two accounts
        Assert.Equal(25m, comida.Months[6]); // Pão de queijo + straight into the group
        Assert.Equal(0m, comida.Months[0]);
        Assert.Equal([_mercado.Id, _paoDeQueijo.Id, _comida.Id], comida.Categories.Select(c => c.CategoryId));
        var mercado = comida.Categories[0];
        Assert.Equal(("Mercado", 140m, 140m, 0m), (mercado.Name, mercado.Total, mercado.Months[2], mercado.Months[6]));
        Assert.Equal(10m, result.ExpenseGroups[2].Months[6]);
        // Like the monthly categories: the expenses before the people deduction
        Assert.Equal(result.TotalExpense + result.PeopleDeduction, result.ExpenseGroups.Sum(g => g.Total));
    }

    [Fact]
    public async Task GetYearlyAsync_AsksForEachWholeMonth()
    {
        Totals([], []);

        await _service.GetYearlyAsync(_userId, 2028);

        await _expenseRepository.ReceivedWithAnyArgs(12).GetTotalsAsync(default, default!);
        await _incomeRepository.ReceivedWithAnyArgs(12).GetTotalsAsync(default, default!);
        await _expenseRepository.Received(1).GetTotalsAsync(_userId, Scope(new DateOnly(2028, 2, 1), new DateOnly(2028, 2, 29)));
        await _expenseRepository.Received(1).GetTotalsAsync(_userId, Scope(new DateOnly(2028, 12, 1), new DateOnly(2028, 12, 31)));
    }

    [Theory]
    [InlineData(1999)]
    [InlineData(2101)]
    public async Task GetYearlyAsync_Throws_WhenTheYearIsInvalid(int year)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _service.GetYearlyAsync(_userId, year));
    }
}
