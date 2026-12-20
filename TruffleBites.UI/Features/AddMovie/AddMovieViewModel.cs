using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Services;
using TruffleBites.UI.Features.Ratings;
using TruffleBites.UI.Messages;
using TruffleBites.UI.Features.Movies;

namespace TruffleBites.UI.Features.AddMovie;

public sealed partial class AddMovieViewModel : ObservableObject, IRecipient<WatchlistChangedMessage>
{
    private readonly IMovieSearchProvider _search;
    private readonly RatingManager _ratings;
    private readonly PreciseRatingBook _book;
    private readonly IRatingPicker _picker;
    private readonly IWatchlistService _watchlist;
    private readonly FavoritesStore _favorites;
    private readonly IMessenger _messenger;

    private readonly IMovieDetailsPresenter _presenter;

    public AddMovieViewModel(
        IMovieSearchProvider search,
        RatingManager ratings,
        PreciseRatingBook book,
        IRatingPicker picker,
        IWatchlistService watchlist,
        FavoritesStore favorites,
        IMovieDetailsPresenter presenter,
        IMessenger messenger)
    {
        _search = search;
        _ratings = ratings;
        _book = book;
        _picker = picker;
        _watchlist = watchlist;
        _favorites = favorites;
        _presenter = presenter;
        _messenger = messenger;

        _favorites.Changed += ApplyFavorites;
        messenger.RegisterAll(this);
    }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SearchCommand))]
    private string _query = "";

    [ObservableProperty]
    private IReadOnlyList<SearchResultViewModel> _results = [];

    [ObservableProperty]
    private string? _statusMessage;

    public void Receive(WatchlistChangedMessage message)
    {
        foreach (var result in Results.Where(r => r.MovieId == message.MovieId))
            result.SetWatchlist(message.IsOnWatchlist);
    }

    [RelayCommand(CanExecute = nameof(CanSearch))]
    private async Task SearchAsync()
    {
        StatusMessage = null;
        try
        {
            var found = await _search.SearchAsync(Query.Trim());

            try
            {
                await _favorites.EnsureLoadedAsync();
            }
            catch (Exception)
            {
                // The hearts then show as off; toggling one still works.
            }

            // TMDB only knows half points; swap in the exact rating wherever one is remembered.
            await _book.EnsureLoadedAsync();

            Results = found
                .Select(m => m.UserRating is { } rating
                    ? m with { UserRating = _book.Effective(m.Id, rating) }
                    : m)
                .Select(m => new SearchResultViewModel(m, _ratings, _picker, _watchlist, _favorites, _presenter, _messenger))
                .ToList();

            if (found.Count == 0)
                StatusMessage = "No movies found.";
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
    }

    private void ApplyFavorites()
    {
        foreach (var result in Results)
            result.IsFavorite = _favorites.IsFavorite(result.MovieId);
    }

    private bool CanSearch() => !string.IsNullOrWhiteSpace(Query);
}