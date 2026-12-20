namespace TruffleBites.Core.Domain;

public static class GenreRules
{
    public const string Animation = "Animation";

    public static bool IsAnimated(IEnumerable<string> genres) =>
        genres.Any(g => string.Equals(g, Animation, StringComparison.OrdinalIgnoreCase));
}