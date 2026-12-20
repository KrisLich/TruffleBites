using TruffleBites.Core.Domain;
using TruffleBites.Core.Services;

namespace TruffleBites.Core.Tests.Services;

public class FilmographyAnalyzerTests
{
    [Theory]
    [InlineData("Self", true)]
    [InlineData("Himself", true)]
    [InlineData("Herself - Host", true)]
    [InlineData("Self (archive footage)", true)]
    [InlineData("Narrator (archive footage)", true)]
    [InlineData("Selfridge", false)]        // a real character whose name starts with "Self"
    [InlineData("Detective Selby", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Recognises_appearances_as_themselves(string? character, bool expected) =>
        Assert.Equal(expected, FilmographyAnalyzer.LooksLikeSelf(character));

    [Fact]
    public void Movies_without_a_date_or_in_the_future_are_unreleased()
    {
        var today = new DateOnly(2026, 11, 7);

        Assert.True(FilmographyAnalyzer.IsReleased(TestData.Credit(1, date: new DateOnly(2026, 11, 7)), today));
        Assert.False(FilmographyAnalyzer.IsReleased(TestData.Credit(2, date: new DateOnly(2027, 1, 1)), today));
        Assert.False(FilmographyAnalyzer.IsReleased(TestData.Credit(3) with { ReleaseDate = null }, today));
    }

    [Fact]
    public void Merging_combines_the_roles_of_a_movie_listed_twice()
    {
        var merged = FilmographyAnalyzer.MergeDuplicates(
        [
            TestData.Credit(1, "Dr. Jekyll"),
            TestData.Credit(1, "Mr. Hyde"),
            TestData.Credit(2, "Self", self: true)
        ]);

        Assert.Equal(2, merged.Count);
        Assert.Equal("Dr. Jekyll / Mr. Hyde", merged.Single(c => c.MovieId == 1).Character);
    }

    [Fact]
    public void A_merged_credit_counts_as_self_only_if_every_role_was()
    {
        var merged = FilmographyAnalyzer.MergeDuplicates(
            [TestData.Credit(1, "Self", self: true), TestData.Credit(1, "Hamlet")]);

        Assert.False(merged.Single().IsSelf);
    }

    [Fact]
    public void Merging_keeps_the_vote_and_popularity_figures()
    {
        var merged = FilmographyAnalyzer.MergeDuplicates(
        [
            new PersonCredit(1, "Heat", new DateOnly(1995, 12, 15), "Vincent", null, false, 8.3, 7000, 42.5),
            new PersonCredit(1, "Heat", new DateOnly(1995, 12, 15), "Also Vincent", null, false, 8.3, 7000, 42.5)
        ]);

        var credit = Assert.Single(merged);
        Assert.Equal(8.3, credit.VoteAverage);
        Assert.Equal(7000, credit.VoteCount);
        Assert.Equal(42.5, credit.Popularity);
    }

    [Fact]
    public void Stats_count_seen_movies_watchlist_movies_and_the_average_rating()
    {
        var ratings = new Dictionary<int, double> { [1] = 8.0, [2] = 6.0 };
        var watchlist = new HashSet<int> { 3, 1 };   // movie 1 is rated, so it doesn't count here

        var stats = FilmographyAnalyzer.Compute(
            [TestData.Credit(1), TestData.Credit(2), TestData.Credit(3), TestData.Credit(4)],
            id => ratings.TryGetValue(id, out var r) ? r : null,
            watchlist.Contains);

        Assert.Equal(4, stats.Total);
        Assert.Equal(2, stats.Seen);
        Assert.Equal(1, stats.OnWatchlist);
        Assert.Equal(7.0, stats.AverageRating);
        Assert.Equal(50.0, stats.Percent);
    }

    [Fact]
    public void Stats_for_an_empty_filmography_do_not_divide_by_zero()
    {
        var stats = FilmographyAnalyzer.Compute([], _ => null, _ => false);

        Assert.Equal(0, stats.Percent);
        Assert.Null(stats.AverageRating);
    }
}