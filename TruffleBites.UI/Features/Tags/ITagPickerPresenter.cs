using TruffleBites.Core.Domain;

namespace TruffleBites.UI.Features.Tags;

public interface ITagPickerPresenter
{
    void Show(MovieSummary movie);
}