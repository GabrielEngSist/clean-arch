namespace Dev.Time.Tracker.Domain.Calendar;

/// <summary>
/// Gregorian Easter (Meeus/Jones/Butcher), used for movable Christian holidays.
/// </summary>
public static class Easter
{
    public static DateOnly ForYear(int year)
    {
        if (year < 1583)
        {
            throw new ArgumentOutOfRangeException(nameof(year), "The Gregorian calendar applies from 1583 onward.");
        }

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
        var day = ((h + l - 7 * m + 114) % 31) + 1;

        return new DateOnly(year, month, day);
    }

    public static DateOnly CarnivalMonday(int year) => ForYear(year).AddDays(-48);

    public static DateOnly CarnivalTuesday(int year) => ForYear(year).AddDays(-47);

    public static DateOnly GoodFriday(int year) => ForYear(year).AddDays(-2);

    public static DateOnly CorpusChristi(int year) => ForYear(year).AddDays(60);
}
