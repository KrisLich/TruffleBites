using TruffleBites.Core.Domain;
using TruffleBites.Core.Services;
using TruffleBites.Core.Tests.Fakes;

namespace TruffleBites.Core.Tests.Services;

public class TagStoreTests
{
    private static readonly Tag Zeta = TestData.NewTag(1, "Zeta");
    private static readonly Tag Alpha = TestData.NewTag(2, "alpha");

    private static (TagStore Store, FakeTagService Service, FakeTagColorStore Colors) Create(
        params TagContents[] tags)
    {
        var service = new FakeTagService(tags);
        var colors = new FakeTagColorStore();
        return (new TagStore(service, colors), service, colors);
    }

    [Fact]
    public async Task Tags_are_listed_alphabetically_ignoring_case()
    {
        var (store, _, _) = Create(TestData.Contents(Zeta), TestData.Contents(Alpha));

        await store.EnsureLoadedAsync();

        Assert.Equal(["alpha", "Zeta"], store.Tags.Select(t => t.Name));
    }

    [Fact]
    public async Task Loading_happens_once_however_often_it_is_requested()
    {
        var (store, service, _) = Create(TestData.Contents(Zeta));

        await store.EnsureLoadedAsync();
        await store.EnsureLoadedAsync();

        Assert.Equal(1, service.Calls.Count(c => c == "load"));
    }

    [Fact]
    public async Task A_movie_reports_the_tags_it_belongs_to()
    {
        var movie = TestData.Movie(10);
        var (store, _, _) = Create(TestData.Contents(Zeta, movie), TestData.Contents(Alpha));

        await store.EnsureLoadedAsync();

        Assert.Equal([Zeta.Id], store.TagsFor(10).Select(t => t.Id));
        Assert.Empty(store.TagsFor(99));
    }

    [Fact]
    public async Task Creating_a_tag_trims_the_name_and_raises_Changed()
    {
        var (store, service, _) = Create();
        var changed = 0;
        store.Changed += () => changed++;

        var tag = await store.CreateAsync("  Rewatch  ");

        Assert.Equal("Rewatch", tag.Name);
        Assert.Contains("create:Rewatch", service.Calls);
        Assert.Equal(1, changed);
    }

    [Fact]
    public async Task Name_checks_ignore_case_and_surrounding_spaces()
    {
        var (store, _, _) = Create(TestData.Contents(Alpha));
        await store.EnsureLoadedAsync();

        Assert.True(store.NameExists("  ALPHA "));
        Assert.False(store.NameExists("beta"));
    }

    [Fact]
    public async Task Setting_a_movies_tags_adds_the_new_ones_and_removes_the_old_ones()
    {
        var movie = TestData.Movie(10);
        var (store, service, _) = Create(TestData.Contents(Zeta, movie), TestData.Contents(Alpha));
        await store.EnsureLoadedAsync();

        await store.SetMovieTagsAsync(movie, [Alpha.Id]);

        Assert.Equal(["add:2:10", "remove:1:10"], service.Calls.Where(c => c != "load").Order());
        Assert.Equal([Alpha.Id], store.TagsFor(10).Select(t => t.Id));
    }

    [Fact]
    public async Task Setting_the_same_tags_again_makes_no_calls_to_TMDB()
    {
        var movie = TestData.Movie(10);
        var (store, service, _) = Create(TestData.Contents(Zeta, movie));
        await store.EnsureLoadedAsync();

        await store.SetMovieTagsAsync(movie, [Zeta.Id]);

        Assert.DoesNotContain(service.Calls, c => c.StartsWith("add") || c.StartsWith("remove"));
    }

    [Fact]
    public async Task A_failure_part_way_keeps_what_succeeded_and_still_raises_Changed()
    {
        var movie = TestData.Movie(10);
        var (store, service, _) = Create(TestData.Contents(Zeta), TestData.Contents(Alpha));
        await store.EnsureLoadedAsync();

        service.FailWhen = call => call == "add:2:10";
        var changed = 0;
        store.Changed += () => changed++;

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => store.SetMovieTagsAsync(movie, [Zeta.Id, Alpha.Id]));

        Assert.Equal(1, changed);
        Assert.DoesNotContain(store.TagsFor(10), t => t.Id == Alpha.Id);

        // Whatever was handled before the failure is kept, whichever order the tags were visited in.
        Assert.Equal(service.Calls.Contains("add:1:10"), store.TagsFor(10).Any(t => t.Id == Zeta.Id));
    }

    [Fact]
    public async Task Deleting_a_tag_also_forgets_its_colour()
    {
        var (store, service, colors) = Create(TestData.Contents(Zeta));
        await store.EnsureLoadedAsync();
        await store.SetColorAsync(Zeta.Id, "teal");

        await store.DeleteAsync(Zeta.Id);

        Assert.Contains("delete:1", service.Calls);
        Assert.DoesNotContain(store.Tags, t => t.Id == Zeta.Id);
        Assert.False(colors.Saved.ContainsKey(Zeta.Id));
    }

    [Fact]
    public async Task A_tag_without_a_chosen_colour_gets_the_same_default_every_time()
    {
        var (store, _, _) = Create(TestData.Contents(Zeta));
        await store.EnsureLoadedAsync();

        var colour = store.ColorFor(Zeta.Id);

        Assert.Equal(colour, store.ColorFor(Zeta.Id));
        Assert.Contains(colour, TagPalette.All);
    }

    [Fact]
    public async Task A_chosen_colour_is_used_and_saved()
    {
        var (store, _, colors) = Create(TestData.Contents(Zeta));
        await store.EnsureLoadedAsync();

        await store.SetColorAsync(Zeta.Id, "red");

        Assert.Equal("red", store.ColorFor(Zeta.Id).Key);
        Assert.Equal("red", colors.Saved[Zeta.Id]);
    }

    [Fact]
    public async Task An_unknown_colour_is_ignored()
    {
        var (store, _, colors) = Create(TestData.Contents(Zeta));
        await store.EnsureLoadedAsync();

        await store.SetColorAsync(Zeta.Id, "no-such-colour");

        Assert.Empty(colors.Saved);
    }
}