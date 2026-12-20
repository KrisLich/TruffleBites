using TruffleBites.Core.Services;

namespace TruffleBites.Core.Tests.Services;

public class TextSearchTests
{
    [Theory]
    [InlineData("Amélie", "amelie", true)]
    [InlineData("Amelie", "amélie", true)]          // works in both directions
    [InlineData("AMÉLIE", "amelie", true)]
    [InlineData("Léon: The Professional", "leon the", false)]   // the colon is part of the text
    [InlineData("Léon: The Professional", "leon: the", true)]
    [InlineData("Mötley Crüe", "motley cru", true)]
    [InlineData("Bjørk", "bjork", true)]
    [InlineData("Straße", "strasse", true)]
    [InlineData("Œuvre", "oeuvre", true)]
    [InlineData("Zodiac", "alien", false)]
    [InlineData(null, "x", false)]
    public void Search_ignores_case_and_accents(string? text, string search, bool expected) =>
        Assert.Equal(expected, TextSearch.Contains(text, search));

    [Fact]
    public void Normalizing_removes_accents_and_lowers_case() =>
        Assert.Equal("amelie poulain", TextSearch.Normalize("Amélie Poulain"));

    [Fact]
    public void Normalizing_nothing_gives_an_empty_string() =>
        Assert.Equal("", TextSearch.Normalize(null));
}