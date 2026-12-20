using CommunityToolkit.Mvvm.ComponentModel;
using TruffleBites.Core.Domain;

namespace TruffleBites.UI.Features.Tags;

public sealed partial class TagChoiceViewModel(Tag tag, bool isChecked) : ObservableObject
{
    public Tag Tag { get; } = tag;
    public string Name => Tag.Name;

    [ObservableProperty]
    private bool _isChecked = isChecked;
}