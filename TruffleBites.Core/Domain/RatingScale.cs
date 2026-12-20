namespace TruffleBites.Core.Domain;

public static class RatingScale
{
    // What TMDB accepts: 0.5 to 10 in half points.
    public const double Min = 0.5;
    public const double Max = 10;
    public const double Step = 0.5;

    // What TruffleBites lets you choose: 0.1 to 10 in tenths. Only the half points exist on TMDB;
    // the tenths are remembered on this PC (see PreciseRatingBook).
    public const double PreciseMin = 0.1;

    public static IReadOnlyList<double> Values { get; } =
        Enumerable.Range(1, 20).Select(i => i * Step).ToArray();

    /// <summary>Is this a value TMDB accepts?</summary>
    public static bool IsValid(double rating) =>
        rating is >= Min and <= Max
        && Math.Abs(rating / Step - Math.Round(rating / Step)) < 1e-9;

    /// <summary>Is this a value TruffleBites accepts (a tenth between 0.1 and 10)?</summary>
    public static bool IsValidPrecise(double rating) =>
        rating is >= PreciseMin and <= Max
        && Math.Abs(rating * 10 - Math.Round(rating * 10)) < 1e-6;

    /// <summary>Cleans up floating-point noise, so 4.6 is always exactly the double nearest to 4.6.</summary>
    public static double RoundToPrecise(double rating) =>
        Math.Round(rating * 10, MidpointRounding.AwayFromZero) / 10;

    /// <summary>The value TMDB will store: the nearest half point, ties going up, never below TMDB's minimum.</summary>
    public static double ToTmdb(double precise) =>
        Math.Clamp(Math.Round(precise / Step, MidpointRounding.AwayFromZero) * Step, Min, Max);
}