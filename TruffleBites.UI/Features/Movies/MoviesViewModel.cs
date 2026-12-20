using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Services;
using TruffleBites.UI.Features.Ratings;
using TruffleBites.UI.Features.Tags;
using TruffleBites.UI.Messages;
using TruffleBites.UI.Services;
using TruffleBites.UI.Shared;

namespace TruffleBites.UI.Features.Movies;

public sealed partial class MoviesViewModel : ObservableObject, IRecipient<MovieRatedMessage>
{
    private readonly IMessenger _messenger;
    private readonly RatingsExporter _exporter;
    private readonly TagStore _tags;
    private readonly ITagPickerPresenter _picker;
    private readonly IRatedMoviesProvider _provider;
    private readonly RatingManager _ratings;
    private readonly PreciseRatingBook _book;
    private readonly IRatingPicker _ratingPicker;
    private readonly IDialogService _dialogs;
    private List<MovieRowViewModel> _allMovies = [];
    private bool _isStale = true;

    private readonly MovieDetailsBackfill _backfill;
    private readonly IMovieDetailsPresenter _presenter;
    private CancellationTokenSource? _detailsCts;

    [ObservableProperty]
    private string _watchTimeText = "";

    [ObservableProperty]
    private string? _detailsProgress;

    [RelayCommand]
    private void OpenDetails(MovieRowViewModel? row)
    {
        if (row is not null)
            _presenter.Show(row.ToSummary());
    }

    private async Task LoadDetailsAsync(IReadOnlyList<MovieRowViewModel> rows)
    {
        _detailsCts?.Cancel();
        _detailsCts = new CancellationTokenSource();

        await _backfill.RunAsync(rows, text =>
        {
            DetailsProgress = text;
            UpdateWatchTime(detailsStillLoading: text is not null);
        }, _detailsCts.Token);
    }

    public MoviesViewModel(
    IRatedMoviesProvider provider,
    RatingManager ratings,
    PreciseRatingBook book,
    IRatingPicker ratingPicker,
    MovieDetailsBackfill backfill,
    IMovieDetailsPresenter presenter,
    TagStore tags,
    ITagPickerPresenter picker,
    FavoritesStore favorites,
    RatingsExporter exporter,
    IDialogService dialogs,
    IMessenger messenger)
    {
        _provider = provider;
        _ratings = ratings;
        _book = book;
        _ratingPicker = ratingPicker;
        _backfill = backfill;
        _presenter = presenter;
        _tags = tags;
        _picker = picker;
        _favorites = favorites;
        _exporter = exporter;
        _dialogs = dialogs;
        _messenger = messenger;
        _tags.Changed += ApplyTags;
        _favorites.Changed += ApplyFavorites;
        messenger.RegisterAll(this);
    }

    private readonly FavoritesStore _favorites;

    [ObservableProperty]
    private IReadOnlyList<MovieRowViewModel> _movies = [];

    [ObservableProperty]
    private string _countText = "";

    [ObservableProperty]
    private string _searchText = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RemoveSelectedCommand), nameof(EditTagsCommand))]
    private MovieRowViewModel? _selectedMovie;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ExportCommand))]
    private bool _isLoading;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private string? _statusMessage;

    public void Receive(MovieRatedMessage message) => _isStale = true;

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
            var movies = await _provider.GetRatedMoviesAsync();

            // TMDB only knows half points; swap in the exact rating wherever one is remembered.
            await _book.EnsureLoadedAsync();
            movies = movies.Select(m => m with { UserRating = _book.Effective(m.Id, m.UserRating) }).ToList();

            SelectedMovie = null;
            _allMovies = movies
                .OrderByDescending(m => m.UserRating)
                .ThenBy(m => m.Title)
                .Select(CreateRow)
                .ToList();
            ApplyFilter();
            _ = LoadDetailsAsync(_allMovies);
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

    [RelayCommand]
    private async Task EditRatingAsync(MovieRowViewModel? row)
    {
        if (row is null)
            return;

        var picked = _ratingPicker.Pick(row.Title, row.UserRating);
        if (picked is { } value && value != row.UserRating)
            await row.ChangeRatingAsync(value);
    }

    [RelayCommand(CanExecute = nameof(CanRemoveSelected))]
    private async Task RemoveSelectedAsync()
    {
        var row = SelectedMovie!;

        var confirmed = await _dialogs.ConfirmAsync(
            "Remove rating",
            $"Remove your rating of {row.UserRating:F1} for \"{row.Title}\"? " +
            "It will also disappear from your TMDB ratings.",
            "Remove");

        if (confirmed)
            await row.RemoveCommand.ExecuteAsync(null);
    }

    private bool CanRemoveSelected() => SelectedMovie is not null;

    private MovieRowViewModel CreateRow(RatedMovie movie)
    {
        var row = new MovieRowViewModel(movie, _ratings);
        row.Removed += OnRowRemoved;
        row.Saved += message =>
        {
            ErrorMessage = null;
            StatusMessage = message;
            _messenger.Send(new RatingsChangedMessage());
        };
        row.Failed += message => { StatusMessage = null; ErrorMessage = message; };
        return row;
    }

    private void OnRowRemoved(MovieRowViewModel row)
    {
        _messenger.Send(new RatingsChangedMessage());
        ErrorMessage = null;
        StatusMessage = $"Removed {row.Title}";

        if (ReferenceEquals(SelectedMovie, row))
            SelectedMovie = null;

        _allMovies = _allMovies.Where(m => !ReferenceEquals(m, row)).ToList();
        UpdateWatchTime(detailsStillLoading: DetailsProgress is not null);
        ApplyFilter();
    }

    [RelayCommand(CanExecute = nameof(CanEditTags))]
    private void EditTags()
    {
        if (SelectedMovie is { } row)
            _picker.Show(row.ToSummary());
    }

    private bool CanEditTags() => SelectedMovie is not null;

    private void ApplyTags()
    {
        foreach (var row in _allMovies)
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
        var kind = SelectedKindFilter.Kind;

        IEnumerable<MovieRowViewModel> rows = _allMovies;

        if (kind != MovieKind.All)
            rows = rows.Where(m => m.IsAnimated == (kind == MovieKind.Animated));

        if (text.Length > 0)
            rows = rows.Where(m => m.Matches(text));

        var filtering = text.Length > 0 || kind != MovieKind.All;

        // Always build new lists: the bound property only notifies when the instance changes.
        Movies = filtering ? rows.ToList() : _allMovies;

        CountText = filtering
            ? $"{Movies.Count} of {_allMovies.Count} movies"
            : $"{_allMovies.Count} movies";
    }

    [RelayCommand(CanExecute = nameof(CanExport))]
    private async Task ExportAsync()
    {
        try
        {
            var message = await _exporter.ExportAsync(_allMovies.Select(r => r.ToSummary()));
            if (message is not null)
            {
                ErrorMessage = null;
                StatusMessage = message;
            }
        }
        catch (Exception ex)
        {
            StatusMessage = null;
            ErrorMessage = $"Could not export: {ex.Message}";
        }
    }

    private bool CanExport() => !IsLoading && _allMovies.Count > 0;

    [RelayCommand]
    private async Task ToggleFavoriteAsync(MovieRowViewModel? row)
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
        foreach (var row in _allMovies)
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

    private void UpdateWatchTime(bool detailsStillLoading)
    {
        var kind = SelectedKindFilter.Kind;

        var rows = kind == MovieKind.All
            ? _allMovies
            : _allMovies.Where(m => m.IsAnimated == (kind == MovieKind.Animated)).ToList();

        if (rows.Count == 0)
        {
            WatchTimeText = "";
            return;
        }

        var label = kind switch
        {
            MovieKind.Animated => "Total watch time (animated)",
            MovieKind.LiveAction => "Total watch time (live action)",
            _ => "Total watch time"
        };

        var total = WatchTime.Sum(rows.Select(m => m.RuntimeMinutes));

        if (total.Counted == 0)
        {
            WatchTimeText = detailsStillLoading ? $"{label}: counting..." : "";
            return;
        }

        var text = $"{label}: {WatchTime.Format(total.Minutes)}";

        if (detailsStillLoading)
            text += $" so far ({total.Counted} of {total.Total} movies counted)";
        else if (total.Missing > 0)
            text += $" ({total.Missing} without a runtime on TMDB)";

        WatchTimeText = text;
    }

    private static readonly IReadOnlyList<MovieKindOption> KindChoices =
[
    new(MovieKind.All, "All movies"),
    new(MovieKind.Animated, "Animated"),
    new(MovieKind.LiveAction, "Live action")
];

    public IReadOnlyList<MovieKindOption> KindFilters => KindChoices;

    [ObservableProperty]
    private MovieKindOption _selectedKindFilter = KindChoices[0];

    partial void OnSelectedKindFilterChanged(MovieKindOption value)
    {
        ApplyFilter();
        UpdateWatchTime(detailsStillLoading: DetailsProgress is not null);
    }
}