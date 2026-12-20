using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Services;
using TruffleBites.UI.Features.Movies;
using TruffleBites.UI.Features.Tags;
using TruffleBites.UI.Messages;
using TruffleBites.UI.Shared;
using TruffleBites.UI.Features.Ratings;
using TruffleBites.Core.Services;

namespace TruffleBites.UI.Features.Watchlist;

public sealed partial class WatchlistViewModel : ObservableObject, IRecipient<WatchlistChangedMessage>
{
    private readonly MovieDetailsBackfill _backfill;
    private readonly IMovieDetailsPresenter _presenter;
    private CancellationTokenSource? _detailsCts;
    private readonly IWatchlistService _watchlist;
    private readonly IMessenger _messenger;
    private List<WatchlistRowViewModel> _all = [];
    private bool _isStale = true;

    private readonly TagStore _tags;
    private readonly ITagPickerPresenter _picker;

    private readonly FavoritesStore _favorites;

    private readonly RatingManager _ratings;
    private readonly IRatingPicker _ratingPicker;

    public WatchlistViewModel(
        IWatchlistService watchlist,
        RatingManager ratings,
        IRatingPicker ratingPicker,
        MovieDetailsBackfill backfill,
        IMovieDetailsPresenter presenter,
        TagStore tags,
        ITagPickerPresenter picker,
        FavoritesStore favorites,
        IMessenger messenger)
    {
        _watchlist = watchlist;
        _ratings = ratings;
        _ratingPicker = ratingPicker;
        _backfill = backfill;
        _presenter = presenter;
        _tags = tags;
        _picker = picker;
        _favorites = favorites;
        _messenger = messenger;

        _tags.Changed += ApplyTags;
        _favorites.Changed += ApplyFavorites;
        messenger.RegisterAll(this);
    }

    [ObservableProperty]
    private IReadOnlyList<WatchlistRowViewModel> _movies = [];

    [ObservableProperty]
    private string _countText = "";

    [ObservableProperty]
    private string _searchText = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RemoveSelectedCommand), nameof(EditTagsCommand))]
    private WatchlistRowViewModel? _selectedMovie;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private string? _statusMessage;

    [ObservableProperty]
    private string? _detailsProgress;

    [RelayCommand]
    private void OpenDetails(WatchlistRowViewModel? row)
    {
        if (row is not null)
            _presenter.Show(row.ToSummary());
    }

    private async Task LoadDetailsAsync(IReadOnlyList<WatchlistRowViewModel> rows)
    {
        _detailsCts?.Cancel();
        _detailsCts = new CancellationTokenSource();

        await _backfill.RunAsync(rows, text => DetailsProgress = text, _detailsCts.Token);
    }

    public void Receive(WatchlistChangedMessage message)
    {
        // Only reload if the change isn't already reflected here
        // (removing from this page also sends the message).
        var known = _all.Any(m => m.Id == message.MovieId);
        if (known != message.IsOnWatchlist)
            _isStale = true;
    }

    public Task EnsureFreshAsync() =>
        _isStale ? LoadCommand.ExecuteAsync(null) : Task.CompletedTask;

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    [RelayCommand]
    private async Task LoadAsync()
    {
        ErrorMessage = null;
        StatusMessage = null;
        IsLoading = true;
        _isStale = false;
        try
        {
            var movies = await _watchlist.GetWatchlistAsync();

            SelectedMovie = null;
            _all = movies
                .OrderBy(m => m.Title)
                .Select(m => new WatchlistRowViewModel(m))
                .ToList();
            ApplyFilter();
            _ = LoadDetailsAsync(_all);
            ApplyTags();
            _ = LoadTagsAsync();
            ApplyFavorites();
            _ = LoadFavoritesAsync();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            _isStale = true;
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanRemoveSelected))]
    private async Task RemoveSelectedAsync()
    {
        var row = SelectedMovie!;
        try
        {
            await _watchlist.RemoveAsync(row.Id);

            SelectedMovie = null;
            _all = _all.Where(m => !ReferenceEquals(m, row)).ToList();
            ApplyFilter();

            ErrorMessage = null;
            StatusMessage = $"Removed {row.Title} from your watchlist";
            _messenger.Send(new WatchlistChangedMessage(row.Id, false));
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not remove {row.Title}: {ex.Message}";
        }
    }

    private bool CanRemoveSelected() => SelectedMovie is not null;

    [RelayCommand(CanExecute = nameof(CanEditTags))]
    private void EditTags()
    {
        if (SelectedMovie is { } row)
            _picker.Show(row.ToSummary());
    }

    private bool CanEditTags() => SelectedMovie is not null;

    private void ApplyTags()
    {
        foreach (var row in _all)
            row.SetTags(_tags.TagsFor(row.Id).Select(t => TagChipViewModel.From(t, _tags)).ToList());
    }

    private async Task LoadTagsAsync()
    {
        try
        {
            await _tags.EnsureLoadedAsync();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not load your tags: {ex.Message}";
        }
    }

    private void ApplyFilter()
    {
        var text = SearchText.Trim();

        Movies = text.Length == 0
            ? _all
            : _all.Where(m => m.Matches(text)).ToList();

        CountText = text.Length == 0
            ? $"{_all.Count} movies"
            : $"{Movies.Count} of {_all.Count} movies";
    }

    [RelayCommand]
    private async Task ToggleFavoriteAsync(WatchlistRowViewModel? row)
    {
        if (row is null)
            return;

        try
        {
            await _favorites.ToggleAsync(row.ToSummary());
            ErrorMessage = null;
        }
        catch (Exception ex)
        {
            StatusMessage = null;
            ErrorMessage = $"Could not update your favorites for {row.Title}: {ex.Message}";
        }
    }

    private void ApplyFavorites()
    {
        foreach (var row in _all)
            row.IsFavorite = _favorites.IsFavorite(row.Id);
    }

    private async Task LoadFavoritesAsync()
    {
        try
        {
            await _favorites.EnsureLoadedAsync();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not load your favorites: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task RateAsync(WatchlistRowViewModel? row)
    {
        if (row is null)
            return;

        var picked = _ratingPicker.Pick(row.Title, null);
        if (picked is not { } value)
            return;

        RatingOutcome outcome;
        try
        {
            outcome = await _ratings.RateAsync(row.Id, value);
        }
        catch (Exception ex)
        {
            StatusMessage = null;
            ErrorMessage = $"Could not save the rating for {row.Title}: {ex.Message}";
            return;
        }

        // A rated movie belongs on the Watched page, so it leaves the watchlist.
        try
        {
            await _watchlist.RemoveAsync(row.Id);
        }
        catch (Exception ex)
        {
            _messenger.Send(new MovieRatedMessage(row.Id, outcome.Value));
            StatusMessage = null;
            ErrorMessage = $"Rated {row.Title} ({outcome.Summary}), but it could not be removed from your watchlist: {ex.Message}";
            return;
        }

        if (ReferenceEquals(SelectedMovie, row))
            SelectedMovie = null;

        _all = _all.Where(m => !ReferenceEquals(m, row)).ToList();
        ApplyFilter();

        ErrorMessage = null;
        StatusMessage = $"Rated {row.Title}: {outcome.Summary}. It moved to Watched.";

        _messenger.Send(new MovieRatedMessage(row.Id, outcome.Value));
        _messenger.Send(new WatchlistChangedMessage(row.Id, false));
    }
}