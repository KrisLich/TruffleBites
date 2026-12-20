using TruffleBites.Core.Services;
using TruffleBites.Core.Tests.Fakes;

namespace TruffleBites.Core.Tests.Services;

public class FavoritesStoreTests
{
    [Fact]
    public async Task Loading_marks_movies_as_favorites_and_lists_them_alphabetically()
    {
        var store = new FavoritesStore(new FakeFavoritesService(
            TestData.Movie(1, "Zodiac"), TestData.Movie(2, "Alien")));

        await store.EnsureLoadedAsync();

        Assert.True(store.IsLoaded);
        Assert.True(store.IsFavorite(1));
        Assert.False(store.IsFavorite(3));
        Assert.Equal(["Alien", "Zodiac"], store.Favorites.Select(m => m.Title));
    }

    [Fact]
    public async Task Adding_updates_the_store_and_raises_Changed()
    {
        var store = new FavoritesStore(new FakeFavoritesService());
        var changed = 0;
        store.Changed += () => changed++;

        await store.AddAsync(TestData.Movie(7));

        Assert.True(store.IsFavorite(7));
        Assert.Equal(1, changed);
    }

    [Fact]
    public async Task Failed_add_changes_nothing_and_stays_quiet()
    {
        var store = new FavoritesStore(new FakeFavoritesService { Fail = true });
        var changed = 0;
        store.Changed += () => changed++;

        await Assert.ThrowsAsync<InvalidOperationException>(() => store.AddAsync(TestData.Movie(7)));

        Assert.False(store.IsFavorite(7));
        Assert.Equal(0, changed);
    }

    [Fact]
    public async Task Toggle_adds_then_removes()
    {
        var store = new FavoritesStore(new FakeFavoritesService());

        await store.ToggleAsync(TestData.Movie(5));
        Assert.True(store.IsFavorite(5));

        await store.ToggleAsync(TestData.Movie(5));
        Assert.False(store.IsFavorite(5));
    }
}