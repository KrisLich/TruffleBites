using TruffleBites.Core.Services;
using TruffleBites.Core.Tests.Fakes;

namespace TruffleBites.Core.Tests.Services;

public class PreciseRatingBookTests
{
    [Fact]
    public async Task Effective_rating_is_the_exact_one_while_it_matches_TMDB()
    {
        var book = new PreciseRatingBook(new FakePreciseRatingStore(new() { [1] = 4.6 }));
        await book.EnsureLoadedAsync();

        Assert.Equal(4.6, book.Effective(1, 4.5));   // 4.6 still rounds to what TMDB has
        Assert.Equal(3.5, book.Effective(1, 3.5));   // changed elsewhere: the old exact value is stale
        Assert.Equal(7.0, book.Effective(2, 7.0));   // nothing remembered
    }

    [Fact]
    public async Task An_exact_value_is_saved_and_used()
    {
        var store = new FakePreciseRatingStore();
        var book = new PreciseRatingBook(store);

        var saved = await book.SetAsync(1, 4.6);

        Assert.True(saved);
        Assert.Equal(4.6, store.Data[1]);
        Assert.Equal(4.6, book.Effective(1, 4.5));
    }

    [Fact]
    public async Task A_half_point_forgets_an_earlier_exact_value()
    {
        var store = new FakePreciseRatingStore(new() { [1] = 4.6 });
        var book = new PreciseRatingBook(store);

        await book.SetAsync(1, 4.5);

        Assert.False(store.Data.ContainsKey(1));
    }

    [Fact]
    public async Task A_failed_disk_write_is_reported_but_the_value_is_kept_for_this_session()
    {
        var book = new PreciseRatingBook(new FakePreciseRatingStore { FailSave = true });

        var saved = await book.SetAsync(1, 4.6);

        Assert.False(saved);
        Assert.Equal(4.6, book.Effective(1, 4.5));
    }

    [Fact]
    public async Task Clearing_forgets_the_exact_value()
    {
        var store = new FakePreciseRatingStore(new() { [1] = 4.6 });
        var book = new PreciseRatingBook(store);

        await book.ClearAsync(1);

        Assert.False(store.Data.ContainsKey(1));
        Assert.Equal(4.5, book.Effective(1, 4.5));
    }
}