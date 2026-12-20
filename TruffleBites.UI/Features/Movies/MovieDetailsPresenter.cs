using System.Windows;
using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Domain;
using TruffleBites.Core.Services;
using TruffleBites.UI.Features.Posters;

namespace TruffleBites.UI.Features.Movies;

public sealed class MovieDetailsPresenter(
    IMovieDetailsProvider provider, FavoritesStore favorites, IPostersPresenter posters)
    : IMovieDetailsPresenter
{
    public void Show(MovieSummary movie)
    {
        var window = new MovieDetailsWindow(new MovieDetailsViewModel(movie, provider, favorites, posters))
        {
            Owner = Application.Current.MainWindow
        };
        window.ShowDialog();
    }
}