using TruffleBites.Core.Services;
using TruffleBites.Core.Tests.Fakes;

namespace TruffleBites.Core.Tests.Services;

public class RatingManagerTests
{
    [Fact]
    public async Task Rating_sends_the_half_point_to_TMDB_and_remembers_the_exact_value()
    {
        var store = new FakePreciseRatingStore();
        var tmdb = new FakeMovieRatingService();
        var manager = new RatingManager(tmdb, new PreciseRatingBook(store));

        var outcome = await manager.RateAsync(1, 4.6);

        Assert.Equal([(1, 4.5)], tmdb.Rated);
        Assert.Equal(4.6, store.Data[1]);
        Assert.Equal(4.6, outcome.Value);
        Assert.Equal(4.5, outcome.TmdbValue);
        Assert.True(outcome.PreciseStored);
        Assert.Contains("TMDB stores", outcome.Summary);
    }

    [Fact]
    public async Task A_half_point_rating_forgets_an_earlier_exact_value()
    {
        var store = new FakePreciseRatingStore(new() { [1] = 4.6 });
        var manager = new RatingManager(new FakeMovieRatingService(), new PreciseRatingBook(store));

        await manager.RateAsync(1, 4.5);

        Assert.False(store.Data.ContainsKey(1));
    }

    [Fact]
    public async Task Nothing_is_remembered_when_TMDB_refuses()
    {
        var store = new FakePreciseRatingStore();
        var manager = new RatingManager(
            new FakeMovieRatingService { Fail = true }, new PreciseRatingBook(store));

        await Assert.ThrowsAsync<InvalidOperationException>(() => manager.RateAsync(1, 4.6));

        Assert.Empty(store.Data);
    }

    [Fact]
    public async Task A_failed_disk_write_is_reported_without_failing_the_rating()
    {
        var manager = new RatingManager(
            new FakeMovieRatingService(), new PreciseRatingBook(new FakePreciseRatingStore { FailSave = true }));

        var outcome = await manager.RateAsync(1, 4.6);

        Assert.False(outcome.PreciseStored);
        Assert.Equal(4.5, outcome.TmdbValue);
        Assert.Contains("could not be saved", outcome.Summary);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(10.5)]
    [InlineData(-1)]
    public async Task Ratings_outside_the_scale_never_reach_TMDB(double rating)
    {
        var tmdb = new FakeMovieRatingService();
        var manager = new RatingManager(tmdb, new PreciseRatingBook(new FakePreciseRatingStore()));

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => manager.RateAsync(1, rating));

        Assert.Empty(tmdb.Rated);
    }

    [Fact]
    public async Task Removing_a_rating_removes_the_exact_value_too()
    {
        var store = new FakePreciseRatingStore(new() { [1] = 4.6 });
        var tmdb = new FakeMovieRatingService();
        var manager = new RatingManager(tmdb, new PreciseRatingBook(store));

        await manager.RemoveAsync(1);

        Assert.Equal([1], tmdb.Removed);
        Assert.False(store.Data.ContainsKey(1));
    }
}