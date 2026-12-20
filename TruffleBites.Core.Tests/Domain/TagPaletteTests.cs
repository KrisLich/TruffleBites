using TruffleBites.Core.Domain;

namespace TruffleBites.Core.Tests.Domain;

public class TagPaletteTests
{
    [Fact]
    public void Every_colour_has_its_own_key() =>
        Assert.Equal(TagPalette.All.Count, TagPalette.All.Select(c => c.Key).Distinct().Count());

    [Fact]
    public void Looking_up_an_unknown_key_finds_nothing() =>
        Assert.Null(TagPalette.Find("no-such-colour"));

    [Fact]
    public void The_default_colour_for_a_tag_is_stable_and_comes_from_the_palette()
    {
        for (var id = 1; id <= 200; id++)
        {
            var colour = TagPalette.DefaultFor(id);

            Assert.Equal(colour, TagPalette.DefaultFor(id));
            Assert.Contains(colour, TagPalette.All);
        }
    }
}