using System.Windows.Media;
using TruffleBites.Core.Domain;
using TruffleBites.Core.Services;

namespace TruffleBites.UI.Shared;

public sealed class TagChipViewModel(string name, Brush background, Brush foreground)
{
    public string Name => name;
    public Brush Background => background;
    public Brush Foreground => foreground;

    public static TagChipViewModel From(Tag tag, TagStore store)
    {
        var color = store.ColorFor(tag.Id);
        return new TagChipViewModel(tag.Name, TagBrushes.Get(color.Background), TagBrushes.Get(color.Foreground));
    }
}

public static class TagBrushes
{
    private static readonly Dictionary<string, Brush> Cache = [];

    public static Brush Get(string hex)
    {
        if (!Cache.TryGetValue(hex, out var brush))
        {
            var created = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            created.Freeze();
            Cache[hex] = brush = created;
        }
        return brush;
    }
}