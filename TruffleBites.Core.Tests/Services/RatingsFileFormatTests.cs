using TruffleBites.Core.Domain;
using TruffleBites.Core.Services;

namespace TruffleBites.Core.Tests.Services;

public class RatingsFileFormatTests
{
    private static readonly UserAccount Account = new(5, "kris", "Kris", null);

    private static RatingsExport Sample() => RatingsFileFormat.CreateExport(
        Account,
        [
            new MovieSummary(1, "Heat", 1995, [], 8.2, 9.0, new Uri("https://image.tmdb.org/t/p/w154/abc123.jpg")),
            new MovieSummary(2, "Unrated", 2001, [], 6.0, null, null)
        ],
        DateTimeOffset.UnixEpoch);

    private static RatingsExport WithMovie(ExportedMovie movie) => Sample() with { Movies = [movie] };

    private static void AssertRejected(RatingsExport export) =>
        Assert.Throws<RatingsFileException>(() => RatingsFileFormat.Parse(RatingsFileFormat.Serialize(export)));

    [Fact]
    public void Round_trip_keeps_rated_movies_and_skips_unrated_ones()
    {
        var parsed = RatingsFileFormat.Parse(RatingsFileFormat.Serialize(Sample()));

        Assert.Equal(5, parsed.AccountId);
        Assert.Equal("Kris", parsed.AccountName);

        var movie = Assert.Single(parsed.Movies);
        Assert.Equal(1, movie.Id);
        Assert.Equal(9.0, movie.Rating);
        Assert.Equal("/abc123.jpg", movie.PosterPath);
    }

    [Fact]
    public void Export_keeps_the_half_point_and_adds_the_exact_value()
    {
        var export = RatingsFileFormat.CreateExport(
            Account,
            [
                new MovieSummary(1, "Heat", 1995, [], 8.2, 4.6, null),
                new MovieSummary(2, "Alien", 1979, [], 8.0, 8.5, null)
            ],
            DateTimeOffset.UnixEpoch);

        var parsed = RatingsFileFormat.Parse(RatingsFileFormat.Serialize(export));

        var heat = parsed.Movies.Single(m => m.Id == 1);
        Assert.Equal(4.5, heat.Rating);
        Assert.Equal(4.6, heat.PreciseRating);

        var alien = parsed.Movies.Single(m => m.Id == 2);
        Assert.Equal(8.5, alien.Rating);
        Assert.Null(alien.PreciseRating);
    }

    [Theory]
    [InlineData(4.6)]
    [InlineData(0.0)]
    [InlineData(10.5)]
    public void Rejects_ratings_that_are_not_on_the_scale(double rating) =>
        AssertRejected(WithMovie(new ExportedMovie(1, "Heat", 1995, rating, null, null)));

    [Fact]
    public void Rejects_an_exact_value_that_disagrees_with_the_half_point() =>
        AssertRejected(WithMovie(new ExportedMovie(1, "Heat", 1995, 5.0, null, null, 4.6))); // 4.6 rounds to 4.5

    [Theory]
    [InlineData("https://evil.example/x.jpg")]
    [InlineData("/../secret.jpg")]
    [InlineData("/a b.jpg")]
    public void Rejects_poster_paths_that_are_not_plain_tmdb_paths(string path) =>
        AssertRejected(WithMovie(new ExportedMovie(1, "Heat", 1995, 8, null, path)));

    [Fact]
    public void Rejects_files_from_a_newer_format_version() =>
        AssertRejected(Sample() with { FormatVersion = RatingsFileFormat.CurrentVersion + 1 });

    [Fact]
    public void Rejects_files_from_other_apps() =>
        AssertRejected(Sample() with { App = "SomethingElse" });

    [Theory]
    [InlineData("")]
    [InlineData("not json at all")]
    [InlineData("{\"hello\": 1}")]
    public void Rejects_garbage(string text) =>
        Assert.Throws<RatingsFileException>(() => RatingsFileFormat.Parse(text));

    [Fact]
    public void Poster_path_is_the_last_segment_of_the_url() =>
        Assert.Equal("/abc123.jpg",
            RatingsFileFormat.PosterPathOf(new Uri("https://image.tmdb.org/t/p/w154/abc123.jpg")));
}