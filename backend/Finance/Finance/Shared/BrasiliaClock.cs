namespace Finance.Shared;

// Today in Brasília time, not the server's (UTC in Docker): at 21h of the last day it's still that day
public static class BrasiliaClock
{
    public static DateOnly Today(TimeProvider timeProvider)
    {
        return DateOnly.FromDateTime(Now(timeProvider));
    }

    // Date and time in Brasília (for texts like "atualizado em 11/12 15:04")
    public static DateTime Now(TimeProvider timeProvider)
    {
        return TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), Zone).DateTime;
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
