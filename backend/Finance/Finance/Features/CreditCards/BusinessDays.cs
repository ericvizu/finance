namespace Finance.Features.CreditCards;

// Business days of the Brazilian banks: no Saturdays, Sundays and the national bank holidays (fixed ones plus the
// ones that move with Easter: Carnival Monday and Tuesday, Good Friday and Corpus Christi, when the banks close too)
public static class BusinessDays
{
    public static bool IsBusinessDay(DateOnly date) =>
        date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday) && !IsHoliday(date);

    public static bool IsHoliday(DateOnly date)
    {
        if ((date.Month, date.Day) is (1, 1) or (4, 21) or (5, 1) or (9, 7) or (10, 12) or (11, 2) or (11, 15)
            or (11, 20) or (12, 25))
        {
            return true;
        }

        var easter = Easter(date.Year);
        return date == easter.AddDays(-48) // Carnival Monday
            || date == easter.AddDays(-47) // Carnival Tuesday
            || date == easter.AddDays(-2) // Good Friday
            || date == easter.AddDays(60); // Corpus Christi
    }

    // `count` business days before `date` (the date itself doesn't count): 4 before Tuesday 05/01/2027 is 29/12/2026
    // (it skips the weekend and New Year's Day)
    public static DateOnly Subtract(DateOnly date, int count)
    {
        var current = date;
        while (count > 0)
        {
            current = current.AddDays(-1);
            if (IsBusinessDay(current))
            {
                count--;
            }
        }
        return current;
    }

    // Easter Sunday (anonymous Gregorian algorithm)
    public static DateOnly Easter(int year)
    {
        var a = year % 19;
        var b = year / 100;
        var c = year % 100;
        var d = b / 4;
        var e = b % 4;
        var f = (b + 8) / 25;
        var g = (b - f + 1) / 3;
        var h = (19 * a + b - d - g + 15) % 30;
        var i = c / 4;
        var k = c % 4;
        var l = (32 + 2 * e + 2 * i - h - k) % 7;
        var m = (a + 11 * h + 22 * l) / 451;
        var month = (h + l - 7 * m + 114) / 31;
        var day = (h + l - 7 * m + 114) % 31 + 1;
        return new DateOnly(year, month, day);
    }
}
