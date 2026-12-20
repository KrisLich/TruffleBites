using TruffleBites.Core.Domain;

namespace TruffleBites.Core.Services;

public static class RatingComparer
{
    public static IReadOnlyList<ComparisonEntry> Compare(IEnumerable<RatedMovie> mine, RatingsExport theirs)
    {
        var mineById = mine.DistinctBy(m => m.Id).ToDictionary(m => m.Id);
        var theirsById = theirs.Movies.DistinctBy(m => m.Id).ToDictionary(m => m.Id);

        var entries = new List<ComparisonEntry>(mineById.Count + theirsById.Count);

        foreach (var m in mineById.Values)
        {
            theirsById.TryGetValue(m.Id, out var t);
            entries.Add(new ComparisonEntry(
                m.Id, m.Title, m.ReleaseYear, m.PosterUri, t?.PosterPath,
                TheirRating(t), m.UserRating, m.CommunityRating));
        }

        foreach (var t in theirsById.Values.Where(t => !mineById.ContainsKey(t.Id)))
        {
            entries.Add(new ComparisonEntry(
                t.Id, t.Title, t.Year, null, t.PosterPath,
                TheirRating(t), null, t.TmdbAverage));
        }

        return entries;
    }

    private static double? TheirRating(ExportedMovie? t) =>
    t is null ? null : t.PreciseRating ?? t.Rating;

    public static ComparisonSummary Summarize(IEnumerable<ComparisonEntry> entries)
    {
        var list = entries.ToList();
        var differences = list
            .Where(e => e.Kind == ComparisonKind.Both)
            .Select(e => e.Difference!.Value)
            .ToList();

        return new ComparisonSummary(
            InCommon: differences.Count,
            SameScore: differences.Count(d => d == 0),
            IRatedHigher: differences.Count(d => d > 0),
            TheyRatedHigher: differences.Count(d => d < 0),
            OnlyTheirs: list.Count(e => e.Kind == ComparisonKind.OnlyTheirs),
            OnlyMine: list.Count(e => e.Kind == ComparisonKind.OnlyMine),
            MeanAbsoluteDifference: differences.Count > 0 ? differences.Average(d => Math.Abs(d)) : (double?)null,
            MeanDifference: differences.Count > 0 ? differences.Average() : (double?)null);
    }
}