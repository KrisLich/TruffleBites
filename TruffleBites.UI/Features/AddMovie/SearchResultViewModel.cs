using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Domain;
using TruffleBites.Core.Services;
using TruffleBites.UI.Features.Movies;
using TruffleBites.UI.Features.Ratings;
using TruffleBites.UI.Messages;

namespace TruffleBites.UI.Features.AddMovie;

public sealed partial class SearchResultViewModel : ObservableObject
{
    private readonly MovieSearchResult _movie;
    private readonly RatingManager _ratings;
    private readonly IRatingPicker _picker;
    private readonly IWatchlistService _watchlist;
    private readonly FavoritesStore _favorites;
    private readonly IMovieDetailsPresenter _presenter;
    private readonly IMessenger _messenger;

    public SearchResultViewModel(
        MovieSearchResult movie,
        RatingManager ratings,
        IRatingPicker picker,
        IWatchlistService watchlist,
        FavoritesStore favorites,
        IMovieDetailsPresenter presenter,
        IMessenger messenger)
    {
        _movie = movie;
        _ratings = ratings;
        _picker = picker;
        _watchlist = watchlist;
        _favorites = favorites;
        _presenter = presenter;
        _messenger = messenger;
        _currentRating = movie.UserRating;
        _isOnWatchlist = movie.IsOnWatchlist;
        _isFavorite = favorites.IsFavorite(movie.Id);
    }

    public int MovieId => _movie.Id;
    public string Heading => _movie.ReleaseYear is { } year ? $"{_movie.Title} ({year})" : _movie.Title;
    public string? Overview => _movie.Overview;
    public Uri? PosterUri => _movie.PosterUri;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsRated), nameof(RatedText), nameof(RateButtonText))]
    private double? _currentRating;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(WatchlistButtonText))]
    private bool _isOnWatchlist;

    [ObservableProperty]
    private bool _isFavorite;

    [ObservableProperty]
    private string? _status;

    public bool IsRated => CurrentRating is not null;
    public string RatedText => $"Your rating: {CurrentRating:0.0}";
    public string RateButtonText => IsRated ? "Change rating" : "Rate";
    public string WatchlistButtonText => IsOnWatchlist ? "Remove from watchlist" : "Add to watchlist";

    /// <summary>Called when the watchlist changed somewhere else in the app.</summary>
    public void SetWatchlist(bool value) => IsOnWatchlist = value;

    private MovieSummary ToSummary() => new(
        _movie.Id, _movie.Title, _movie.ReleaseYear, _movie.Genres ?? [],
        _movie.CommunityRating, CurrentRating, _movie.PosterUri);

    [RelayCommand]
    private void ShowDetails() => _presenter.Show(ToSummary());

    [RelayCommand]
    private async Task RateAsync()
    {
        var picked = _picker.Pick(_movie.Title, CurrentRating);
        if (picked is not { } value || value == CurrentRating)
            return;

        Status = null;
        try
        {
            var outcome = await _ratings.RateAsync(_movie.Id, value);
            CurrentRating = outcome.Value;
            _messenger.Send(new MovieRatedMessage(_movie.Id, outcome.Value));
            Status = $"Saved {outcome.Summary}";
        }
        catch (Exception ex)
        {
            Status = $"Failed: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task ToggleWatchlistAsync()
    {
        var target = !IsOnWatchlist;
        Status = null;
        try
        {
            if (target)
                await _watchlist.AddAsync(_movie.Id);
            else
                await _watchlist.RemoveAsync(_movie.Id);

            IsOnWatchlist = target;
            _messenger.Send(new WatchlistChangedMessage(_movie.Id, target));
            Status = target ? "Added to your watchlist" : "Removed from your watchlist";
        }
        catch (Exception ex)
        {
            Status = $"Failed: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task ToggleFavoriteAsync()
    {
        Status = null;
        try
        {
            await _favorites.ToggleAsync(ToSummary());
        }
        catch (Exception ex)
        {
            Status = $"Failed: {ex.Message}";
        }
    }
}