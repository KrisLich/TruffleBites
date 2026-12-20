using TruffleBites.Core.Domain;
using TruffleBites.UI.Shared;

namespace TruffleBites.UI.Features.Tags;

public sealed class TagRowViewModel(Tag tag, int movieCount, TagChipViewModel chip)
{
    public int Id => tag.Id;
    public string Name => tag.Name;
    public int MovieCount => movieCount;
    public TagChipViewModel Chip => chip;
}