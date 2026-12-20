using TruffleBites.Core.Domain;
using TruffleBites.Core.Services;

namespace TruffleBites.Core.Tests.Services;

public class RatingComparerTests
{
    [Fact]
    public void Splits_movies_into_both_only_theirs_and_only_mine()
    {
        var entries = RatingComparer.Compare(
            [TestData.Rated(1, 8), TestData.Rated(2, 6)],
            TestData.Export((1, 7), (3, 9)));

        Assert.Equal(ComparisonKind.Both, entries.Single(e => e.MovieId == 1).Kind);
        Assert.Equal(ComparisonKind.OnlyMine, entries.Single(e => e.MovieId == 2).Kind);
        Assert.Equal(ComparisonKind.OnlyTheirs, entries.Single(e => e.MovieId == 3).Kind);
    }

    [Fact]
    public void Difference_is_my_rating_minus_theirs()
    {
        var entry = RatingComparer.Compare([TestData.Rated(1, 8)], TestData.Export((1, 6.5))).Single();

        Assert.Equal(1.5, entry.Difference);
    }

    [Fact]
    public void Summary_counts_and_averages_only_shared_movies()
    {
        var entries = RatingComparer.Compare(
            [TestData.Rated(1, 8), TestData.Rated(2, 6), TestData.Rated(3, 5), TestData.Rated(4, 9)],
            TestData.Export((1, 8), (2, 7), (3, 3), (5, 10)));

        var summary = RatingComparer.Summarize(entries);

        Assert.Equal(3, summary.InCommon);          // movies 1, 2, 3
        Assert.Equal(1, summary.SameScore);         // movie 1
        Assert.Equal(1, summary.TheyRatedHigher);   // movie 2 (6 vs 7)
        Assert.Equal(1, summary.IRatedHigher);      // movie 3 (5 vs 3)
        Assert.Equal(1, summary.OnlyMine);          // movie 4
        Assert.Equal(1, summary.OnlyTheirs);        // movie 5
        Assert.Equal(1.0, summary.MeanAbsoluteDifference);          // (0 + 1 + 2) / 3
        Assert.Equal(1.0 / 3, summary.MeanDifference!.Value, 5);    // (0 - 1 + 2) / 3
    }

    [Fact]
    public void Summary_has_no_averages_without_shared_movies()
    {
        var summary = RatingComparer.Summarize(
            RatingComparer.Compare([TestData.Rated(1, 8)], TestData.Export((2, 7))));

        Assert.Null(summary.MeanAbsoluteDifference);
        Assert.Null(summary.MeanDifference);
    }

    [Fact]
    public void Comparison_uses_their_exact_rating_when_the_file_has_one()
    {
        var theirs = TestData.ExportOf(new ExportedMovie(1, "Heat", 1995, 4.5, null, null, 4.6));

        var entry = RatingComparer.Compare([TestData.Rated(1, 4.5)], theirs).Single();

        Assert.Equal(4.6, entry.TheirRating);
        Assert.Equal(-0.1, entry.Difference);   // mine minus theirs, without floating-point noise
    }
}