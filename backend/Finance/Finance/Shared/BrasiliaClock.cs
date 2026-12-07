namespace Finance.Shared;

// Today in Brasília time, not the server's (UTC in Docker): at 21h of the last day it's still that day
public static class BrasiliaClock
{
    public static DateOnly Today(TimeProvider timeProvider)
    {
        var now = TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), Zone);
        return DateOnly.FromDateTime(now.DateTime);
    }

    private static readonly TimeZoneInfo Zone = FindZone();

    // Without the time zone database, UTC-3 (Brazil has no daylight saving time since 2019)
    private static TimeZoneInfo FindZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.CreateCustomTimeZone("Brasilia", TimeSpan.FromHours(-3), "Brasilia", "Brasilia");
        }
    }
}
