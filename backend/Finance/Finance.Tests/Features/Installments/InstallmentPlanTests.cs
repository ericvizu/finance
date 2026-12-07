using Finance.Features.Installments;

namespace Finance.Tests.Features.Installments;

public class InstallmentPlanTests
{
    [Fact]
    public void Build_SplitsEvenly_OnePerMonth()
    {
        // The headphones of the spreadsheet: 6 x 56.24
        var plan = InstallmentPlan.Build(337.44m, 6, new DateOnly(2026, 11, 20));

        Assert.Equal(6, plan.Count);
        Assert.All(plan, p => Assert.Equal(56.24m, p.Amount));
        Assert.Equal(Enumerable.Range(1, 6), plan.Select(p => p.Number));
        Assert.Equal(new DateOnly(2026, 11, 20), plan[0].Date);
        Assert.Equal(new DateOnly(2026, 12, 20), plan[1].Date);
        Assert.Equal(new DateOnly(2027, 4, 20), plan[5].Date);
    }

    [Fact]
    public void Build_PutsTheLeftoverCentsInTheFirstInstallment()
    {
        var plan = InstallmentPlan.Build(100m, 3, new DateOnly(2026, 12, 7));

        Assert.Equal([33.34m, 33.33m, 33.33m], plan.Select(p => p.Amount));
        Assert.Equal(100m, plan.Sum(p => p.Amount));
    }

    [Fact]
    public void Build_Day31FallsOnTheLastDayOfShorterMonths_WithoutDrifting()
    {
        var plan = InstallmentPlan.Build(90m, 3, new DateOnly(2027, 1, 31));

        Assert.Equal(
            [new DateOnly(2027, 1, 31), new DateOnly(2027, 2, 28), new DateOnly(2027, 3, 31)],
            plan.Select(p => p.Date));
    }

    [Fact]
    public void Build_Throws_WhenTheTotalHasLessThanOneCentPerInstallment()
    {
        var ex = Assert.Throws<ArgumentException>(() => InstallmentPlan.Build(0.02m, 3, new DateOnly(2026, 12, 7)));

        Assert.Equal("Total amount must be at least one cent per installment.", ex.Message);
    }
}
