using System.Windows.Media;
using TruffleBites.Core.Domain;
using TruffleBites.UI.Shared;

namespace TruffleBites.UI.Features.Tags;

public sealed class ColorChoiceViewModel(TagColorOption option, bool isSelected)
{
    public string Key => option.Key;
    public string Name => option.Name;
    public Brush Brush => TagBrushes.Get(option.Background);
    public bool IsSelected => isSelected;
}