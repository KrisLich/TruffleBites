using TruffleBites.Core.Domain;

namespace TruffleBites.Core.Tests.Domain;

public class GenreRulesTests
{
    [Theory]
    [InlineData("Animation", true)]
    [InlineData("animation", true)]
    [InlineData("Comedy,Animation", true)]
    [InlineData("Comedy,Drama", false)]
    [InlineData("", false)]
    public void Animated_means_the_Animation_genre(string genres, bool expected) =>
        Assert.Equal(expected, GenreRules.IsAnimated(genres.Split(',', StringSplitOptions.RemoveEmptyEntries)));
}