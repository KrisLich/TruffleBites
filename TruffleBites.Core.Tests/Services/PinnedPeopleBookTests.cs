using TruffleBites.Core.Domain;
using TruffleBites.Core.Services;
using TruffleBites.Core.Tests.Fakes;

namespace TruffleBites.Core.Tests.Services;

public class PinnedPeopleBookTests
{
    [Fact]
    public async Task Pinning_and_unpinning_saves_and_raises_Changed()
    {
        var store = new FakePinnedPeopleStore();
        var book = new PinnedPeopleBook(store, PersonRole.Actor);
        var changed = 0;
        book.Changed += () => changed++;

        await book.PinAsync(new PersonSummary(7, "Ana", null));
        Assert.True(book.IsPinned(7));
        Assert.Single(store.Data[PersonRole.Actor]);

        await book.PinAsync(new PersonSummary(7, "Ana", null)); // pinning twice changes nothing
        Assert.Single(store.Data[PersonRole.Actor]);

        await book.UnpinAsync(7);
        Assert.False(book.IsPinned(7));
        Assert.Empty(store.Data[PersonRole.Actor]);
        Assert.True(changed >= 2);
    }

    [Fact]
    public async Task A_failed_save_leaves_the_pinned_list_unchanged()
    {
        var book = new PinnedPeopleBook(new FakePinnedPeopleStore { FailSave = true }, PersonRole.Actor);

        await Assert.ThrowsAsync<IOException>(() => book.PinAsync(new PersonSummary(7, "Ana", null)));

        Assert.False(book.IsPinned(7));
    }

    [Fact]
    public async Task Actors_and_directors_are_pinned_separately()
    {
        var store = new FakePinnedPeopleStore();
        var actors = new PinnedPeopleBook(store, PersonRole.Actor);
        var directors = new PinnedPeopleBook(store, PersonRole.Director);

        await actors.PinAsync(new PersonSummary(1, "Ana", null));
        await directors.PinAsync(new PersonSummary(2, "Ben", null));

        Assert.True(actors.IsPinned(1));
        Assert.False(actors.IsPinned(2));
        Assert.True(directors.IsPinned(2));
        Assert.False(directors.IsPinned(1));
    }

    [Fact]
    public async Task Pinned_people_are_listed_alphabetically()
    {
        var book = new PinnedPeopleBook(new FakePinnedPeopleStore(), PersonRole.Actor);

        await book.PinAsync(new PersonSummary(1, "Zed", null));
        await book.PinAsync(new PersonSummary(2, "Amy", null));

        Assert.Equal(["Amy", "Zed"], book.People.Select(p => p.Name));
    }
}