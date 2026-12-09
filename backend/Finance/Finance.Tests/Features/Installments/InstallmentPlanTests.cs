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
    public void Build_RoundsEveryInstallmentDown_ToTheSameValue()
    {
        // The video card: 6299.99 in 12 is 12 x 524.99 = 6299.88
        var plan = InstallmentPlan.Build(6299.99m, 12, new DateOnly(2026, 11, 28));

        Assert.All(plan, p => Assert.Equal(524.99m, p.Amount));
        Assert.Equal(6299.88m, plan.Sum(p => p.Amount));
    }

    [Fact]
    public void Build_UsesTheDatesGiven_ForACard()
    {
        DateOnly[] dates = [new(2026, 11, 28), new(2026, 12, 29), new(2027, 1, 29)];

        var plan = InstallmentPlan.Build(90m, 3, dates[0], dates);

        Assert.Equal(dates, plan.Select(p => p.Date));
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
