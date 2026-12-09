using Finance.Features.CreditCards;

namespace Finance.Tests.Features.CreditCards;

public class BusinessDaysTests
{
    [Theory]
    [InlineData(2026, 4, 5)]
    [InlineData(2027, 3, 28)]
    [InlineData(2024, 3, 31)]
    public void Easter_ReturnsTheSunday(int year, int month, int day)
    {
        Assert.Equal(new DateOnly(year, month, day), BusinessDays.Easter(year));
    }

    [Theory]
    [InlineData("2026-01-01")] // New Year's Day
    [InlineData("2026-02-16")] // Carnival Monday
    [InlineData("2026-02-17")] // Carnival Tuesday
    [InlineData("2026-04-03")] // Good Friday
    [InlineData("2026-06-04")] // Corpus Christi
    [InlineData("2026-11-02")] // All Souls' Day
    [InlineData("2026-11-20")] // Black Consciousness Day
    [InlineData("2026-12-25")]
    public void IsHoliday_KnowsTheBankHolidays(string date)
    {
        Assert.True(BusinessDays.IsHoliday(DateOnly.Parse(date)));
        Assert.False(BusinessDays.IsBusinessDay(DateOnly.Parse(date)));
    }

    [Fact]
    public void IsBusinessDay_FalseOnWeekends()
    {
        Assert.False(BusinessDays.IsBusinessDay(new DateOnly(2026, 12, 5))); // Saturday
        Assert.False(BusinessDays.IsBusinessDay(new DateOnly(2026, 12, 6))); // Sunday
        Assert.True(BusinessDays.IsBusinessDay(new DateOnly(2026, 12, 7)));
    }

    // The Picpay closings: 4 business days before the due date on the 5th
    [Theory]
    [InlineData("2026-10-05", "2026-09-29")] // Monday: skips the weekend
    [InlineData("2026-11-05", "2026-10-29")] // Thursday: skips All Souls' Day (Monday 02/11)
    [InlineData("2027-01-05", "2026-12-29")] // Tuesday: skips New Year's Day
    public void Subtract_CountsOnlyBusinessDays(string due, string closing)
    {
        Assert.Equal(DateOnly.Parse(closing), BusinessDays.Subtract(DateOnly.Parse(due), 4));
    }
}
