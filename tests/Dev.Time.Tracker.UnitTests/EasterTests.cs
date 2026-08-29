using Dev.Time.Tracker.Domain.Calendar;

namespace Dev.Time.Tracker.UnitTests;

public class EasterTests
{
    [Theory]
    [InlineData(2024, 3, 31)]
    [InlineData(2025, 4, 20)]
    [InlineData(2026, 4, 5)]
    [InlineData(2023, 4, 9)]
    public void Calculates_gregorian_easter(int year, int month, int day)
    {
        Assert.Equal(new DateOnly(year, month, day), Easter.ForYear(year));
    }

    [Fact]
    public void Carnival_and_corpus_christi_2024()
    {
        Assert.Equal(new DateOnly(2024, 2, 12), Easter.CarnivalMonday(2024));
        Assert.Equal(new DateOnly(2024, 2, 13), Easter.CarnivalTuesday(2024));
        Assert.Equal(new DateOnly(2024, 3, 29), Easter.GoodFriday(2024));
        Assert.Equal(new DateOnly(2024, 5, 30), Easter.CorpusChristi(2024));
    }
}
