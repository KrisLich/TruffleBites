using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Diagnostics;
using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Domain;
using TruffleBites.UI.Formatting;
using TruffleBites.Core.Services;
using TruffleBites.UI.Features.Posters;

namespace TruffleBites.UI.Features.Movies;

public sealed partial class MovieDetailsViewModel(
    MovieSummary movie, IMovieDetailsProvider provider, FavoritesStore favorites, IPostersPresenter posters)
    : ObservableObject
{

    [RelayCommand]
    private void ShowPosters() => posters.Show(movie);

    [ObservableProperty]
    private bool _isFavorite = favorites.IsFavorite(movie.Id);

    [RelayCommand]
    private async Task ToggleFavoriteAsync()
    {
        try
        {
            await favorites.ToggleAsync(movie);
            IsFavorite = favorites.IsFavorite(movie.Id);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not update your favorites: {ex.Message}";
        }
    }

    public string Title => movie.Title;

    public string YearAndGenres => string.Join("  ·  ",
        new[] { movie.ReleaseYear?.ToString(), string.Join(", ", movie.Genres) }
            .Where(s => !string.IsNullOrEmpty(s)));

    public string RatingsText
    {
        get
        {
            var parts = new List<string>();
            if (movie.UserRating is { } mine)
                parts.Add($"Your rating {mine:F1}");
            if (movie.CommunityRating > 0)
                parts.Add($"TMDB {movie.CommunityRating:F1}");
            return string.Join("   ·   ", parts);
        }
    }

    [ObservableProperty]
    private Uri? _posterUri = movie.PosterUri;

    [ObservableProperty]
    private string? _overview;

    [ObservableProperty]
    private string? _director;

    [ObservableProperty]
    private string? _runtimeText;

    [ObservableProperty]
    private IReadOnlyList<CastMember> _cast = [];

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTagline))]
    private string? _tagline;

    public bool HasTagline => !string.IsNullOrWhiteSpace(Tagline);

    [RelayCommand]
    private async Task LoadAsync()
    {
        IsLoading = true;
        ErrorMessage = null;

        try
        {
            await favorites.EnsureLoadedAsync();
            IsFavorite = favorites.IsFavorite(movie.Id);
        }
        catch (Exception)
        {
            // The heart stays as it was; the details below don't depend on it.
        }

        try
        {
            var details = await provider.GetDetailsAsync(movie.Id);

            PosterUri = details.PosterUri ?? movie.PosterUri; // swap in the larger poster
            Overview = string.IsNullOrWhiteSpace(details.Overview) ? "No synopsis available." : details.Overview;
            Director = details.Director;
            RuntimeText = RuntimeFormat.Format(details.RuntimeMinutes);
            Cast = details.Cast;
            Tagline = details.Tagline;
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsLoading = false;
        }
    }
}