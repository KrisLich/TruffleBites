using TruffleBites.Core.Domain;
using TruffleBites.Core.Services;

namespace TruffleBites.Core.Tests;

/// <summary>The one place that builds domain records for tests, so a changed record shape means one edit.</summary>
internal static class TestData
{
    public static MovieSummary Movie(int id, string? title = null, double? myRating = null) =>
        new(id, title ?? $"Movie {id}", 2000, [], 7.0, myRating, null);

    public static RatedMovie Rated(int id, double rating) =>
        new(id, $"Movie {id}", 2000, rating, 7.0, [], null);

    public static RatingsExport Export(params (int Id, double Rating)[] movies) =>
        ExportOf(movies.Select(m => new ExportedMovie(m.Id, $"Movie {m.Id}", 2000, m.Rating, null, null)).ToArray());

    public static RatingsExport ExportOf(params ExportedMovie[] movies) =>
        new(RatingsFileFormat.CurrentVersion, RatingsFileFormat.AppName, DateTimeOffset.UnixEpoch, 99, "Alex", movies);

    public static PersonCredit Credit(
        int id, string? character = "Role", DateOnly? date = null, bool self = false) =>
        new(id, $"Movie {id}", date ?? new DateOnly(2000, 1, 1), character, null, self);

    public static Tag NewTag(int id, string name) => new(id, name, null);

    public static TagContents Contents(Tag tag, params MovieSummary[] movies) => new(tag, movies);
}