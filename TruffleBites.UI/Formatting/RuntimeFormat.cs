namespace TruffleBites.UI.Formatting;

public static class RuntimeFormat
{
    public static string Format(int? minutes) =>
        minutes is { } m ? $"{m / 60}h {m % 60:00}m" : "";
}
