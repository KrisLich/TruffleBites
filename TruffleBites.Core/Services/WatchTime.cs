namespace TruffleBites.Core.Services;

public sealed record WatchTimeTotal(long Minutes, int Counted, int Total)
{
    public int Missing => Total - Counted;
}

public static class WatchTime
{
    public static WatchTimeTotal Sum(IEnumerable<int?> runtimesInMinutes)
    {
        long minutes = 0;
        var counted = 0;
        var total = 0;

        foreach (var runtime in runtimesInMinutes)
        {
            total++;
            if (runtime is > 0)
            {
                minutes += runtime.Value;
                counted++;
            }
        }

        return new WatchTimeTotal(minutes, counted, total);
    }

    /// <summary>"412 h 30 min", with the length in days added once it gets long.</summary>
    public static string Format(long minutes)
    {
        var hours = minutes / 60;
        var rest = minutes % 60;

        var text = $"{hours:N0} h {rest} min";
        if (hours >= 48)
            text += $" (about {minutes / 1440.0:0.#} days)";

        return text;
    }
}