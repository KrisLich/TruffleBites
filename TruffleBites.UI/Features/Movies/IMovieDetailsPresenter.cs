using TruffleBites.Core.Domain;

namespace TruffleBites.UI.Features.Movies;

public interface IMovieDetailsPresenter
{
    void Show(MovieSummary movie);
}