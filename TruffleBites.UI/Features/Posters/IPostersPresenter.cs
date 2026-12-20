using TruffleBites.Core.Domain;

namespace TruffleBites.UI.Features.Posters;

public interface IPostersPresenter
{
    void Show(MovieSummary movie);
}