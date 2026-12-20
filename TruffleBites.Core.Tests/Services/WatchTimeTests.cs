using TruffleBites.Core.Services;

namespace TruffleBites.Core.Tests.Services;

public class WatchTimeTests
{
    [Fact]
    public void Adds_up_known_runtimes_and_counts_the_missing_ones()
    {
        var total = WatchTime.Sum([90, 120, null, 0, 150]);

        Assert.Equal(360, total.Minutes);
        Assert.Equal(3, total.Counted);
        Assert.Equal(5, total.Total);
        Assert.Equal(2, total.Missing);
    }

    [Fact]
    public void The_watch_time_of_nothing_is_zero() =>
        Assert.Equal(0, WatchTime.Sum([]).Minutes);

    [Theory]
    [InlineData(45, "0 h 45 min")]
    [InlineData(150, "2 h 30 min")]
    public void Short_watch_times_show_hours_and_minutes(long minutes, string expected) =>
        Assert.Equal(expected, WatchTime.Format(minutes).Replace("\u00A0", " "));

    [Fact]
    public void Long_watch_times_also_show_days()
    {
        var text = WatchTime.Format(60 * 120); // 120 hours is exactly 5 days

        Assert.Contains("120 h 0 min", text);
        Assert.Contains("5 days", text);
    }
}