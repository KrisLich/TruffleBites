namespace TruffleBites.Core.Domain;

public sealed record TagColorOption(string Key, string Name, string Background, string Foreground);

public static class TagPalette
{
    public static IReadOnlyList<TagColorOption> All { get; } =
    [
        new("violet", "Violet", "#6D4AE0", "#FFFFFF"),
        new("blue",   "Blue",   "#2F6FDE", "#FFFFFF"),
        new("teal",   "Teal",   "#0F8B8D", "#FFFFFF"),
        new("green",  "Green",  "#2E8B57", "#FFFFFF"),
        new("amber",  "Amber",  "#A8680F", "#FFFFFF"),
        new("orange", "Orange", "#C2571A", "#FFFFFF"),
        new("red",    "Red",    "#C0392B", "#FFFFFF"),
        new("pink",   "Pink",   "#C2417A", "#FFFFFF"),
        new("slate",  "Slate",  "#5B6B7F", "#FFFFFF")
    ];

    public static TagColorOption? Find(string? key) => All.FirstOrDefault(c => c.Key == key);

    /// <summary>A stable colour for a tag nobody has coloured yet.</summary>
    public static TagColorOption DefaultFor(int tagId)
    {
        // Spread the ids out, so tags created one after another don't get neighbouring colours.
        var hash = unchecked((uint)tagId * 2654435761u);
        return All[(int)(hash % (uint)All.Count)];
    }
}