using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using System.IO;
using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Domain;
using TruffleBites.Core.Services;
using TruffleBites.UI.Features.Movies;
using TruffleBites.UI.Features.Ratings;
using TruffleBites.UI.Messages;
using TruffleBites.UI.Services;
using TruffleBites.UI.Shared;
using TruffleBites.UI.Features.Ratings;

namespace TruffleBites.UI.Features.Compare;

public sealed partial class CompareViewModel : ObservableObject,
    IRecipient<MovieRatedMessage>, IRecipient<RatingsChangedMessage>, IRecipient<WatchlistChangedMessage>
{
    private static readonly IReadOnlyList<FilterOption> Options =
    [
        new(ComparisonFilter.All, "All movies"),
        new(ComparisonFilter.Both, "Rated by both"),
        new(ComparisonFilter.OnlyTheirs, "Only they rated"),
        new(ComparisonFilter.OnlyMine, "Only I rated")
    ];

    private readonly IImportedListStore _store;
    private readonly IRatedMoviesProvider _ratings;
    private readonly RatingManager _ratingService;
    private readonly PreciseRatingBook _book;
    private readonly IRatingPicker _ratingPicker;
    private readonly IWatchlistService _watchlist;
    private readonly IAuthenticationService _authentication;
    private readonly IImageUrls _images;
    private readonly IFileDialogs _files;
    private readonly IDialogService _dialogs;
    private readonly MovieDetailsBackfill _backfill;
    private readonly IMovieDetailsPresenter _presenter;
    private readonly IMessenger _messenger;

    private IReadOnlyList<RatedMovie> _myRatings = [];
    private HashSet<int> _watchlistIds = [];
    private List<ComparisonRowViewModel> _allRows = [];
    private CancellationTokenSource? _detailsCts;
    private bool _listsLoaded;
    private bool _ratingsStale = true;
    private bool _watchlistLoaded;
    private int _rebuildVersion;

    public CompareViewModel(
    IImportedListStore store,
    IRatedMoviesProvider ratings,
    RatingManager ratingService,
    PreciseRatingBook book,
    IRatingPicker ratingPicker,
    IWatchlistService watchlist,
    IAuthenticationService authentication,
    IImageUrls images,
    IFileDialogs files,
    IDialogService dialogs,
    MovieDetailsBackfill backfill,
    IMovieDetailsPresenter presenter,
    IMessenger messenger)
    {
        _store = store;
        _ratings = ratings;
        _ratingService = ratingService;
        _book = book;
        _ratingPicker = ratingPicker;
        _watchlist = watchlist;
        _authentication = authentication;
        _images = images;
        _files = files;
        _dialogs = dialogs;
        _backfill = backfill;
        _presenter = presenter;
        _messenger = messenger;
        _selectedFilter = Options[0];
        messenger.RegisterAll(this);
    }

    public IReadOnlyList<FilterOption> FilterOptions => Options;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoLists))]
    private IReadOnlyList<ImportedListViewModel> _lists = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedList))]
    [NotifyCanExecuteChangedFor(nameof(DeleteListCommand))]
    private ImportedListViewModel? _selectedList;

    [ObservableProperty]
    private IReadOnlyList<ComparisonRowViewModel> _rows = [];

    [ObservableProperty]
    private ComparisonRowViewModel? _selectedRow;

    [ObservableProperty]
    private FilterOption _selectedFilter;

    [ObservableProperty]
    private string _searchText = "";

    [ObservableProperty]
    private string _countText = "";

    [ObservableProperty]
    private string _theirColumnHeader = "Their rating";

    [ObservableProperty]
    private string _summaryLine1 = "";

    [ObservableProperty]
    private string _summaryLine2 = "";

    [ObservableProperty]
    private string _summaryLine3 = "";

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private string? _statusMessage;

    [ObservableProperty]
    private string? _detailsProgress;

    public bool HasNoLists => Lists.Count == 0;
    public bool HasSelectedList => SelectedList is not null;

    public void Receive(MovieRatedMessage message) => _ratingsStale = true;
    public void Receive(RatingsChangedMessage message) => _ratingsStale = true;

    public void Receive(WatchlistChangedMessage message)
    {
        // Applied directly, so no reload is needed. It also covers changes this page sent itself.
        if (message.IsOnWatchlist)
            _watchlistIds.Add(message.MovieId);
        else
            _watchlistIds.Remove(message.MovieId);

        foreach (var row in _allRows.Where(r => r.Id == message.MovieId))
            row.SetWatchlist(message.IsOnWatchlist);
    }

    partial void OnSelectedListChanged(ImportedListViewModel? value)
    {
        TheirColumnHeader = value is null ? "Their rating" : $"{value.OwnerName}'s rating";
        _ = RebuildAsync();
    }

    partial void OnSelectedFilterChanged(FilterOption value) => ApplyFilter();
    partial void OnSearchTextChanged(string value) => ApplyFilter();

    /// <summary>Called whenever the page is shown.</summary>
    public async Task EnsureLoadedAsync()
    {
        if (!_listsLoaded)
        {
            await ReloadListsAsync(null); // selecting a list starts the comparison
            return;
        }

        if (_ratingsStale && SelectedList is not null)
            await RebuildAsync();
    }

    [RelayCommand]
    private async Task ReloadAsync()
    {
        _ratingsStale = true;
        _watchlistLoaded = false;
        await RebuildAsync();
    }

    [RelayCommand]
    private async Task ImportAsync()
    {
        var path = _files.AskOpenPath(RatingsExporter.FileFilter);
        if (path is not null)
            await ImportFileAsync(path);
    }

    public async Task ImportFileAsync(string path)
    {
        ErrorMessage = null;
        StatusMessage = null;
        try
        {
            if (new FileInfo(path).Length > RatingsFileFormat.MaxFileBytes)
                throw new RatingsFileException("That file is too large to be a ratings export.");

            var export = RatingsFileFormat.Parse(await File.ReadAllTextAsync(path));

            if (export.AccountId == _authentication.CurrentAccount?.Id
                && !await _dialogs.ConfirmAsync(
                    "This is your own export",
                    "This file was exported from your own account, so every rating will match. Import it anyway?",
                    "Import anyway"))
            {
                return;
            }

            var existing = Lists.FirstOrDefault(l => l.AccountId == export.AccountId);
            if (existing is not null
                && !await _dialogs.ConfirmAsync(
                    "Replace existing list?",
                    $"You already have a list from {existing.OwnerName}, exported {existing.ExportedText}. " +
                    $"Replace it with this one, exported {export.ExportedAt.ToLocalTime():d MMM yyyy}?",
                    "Replace"))
            {
                return;
            }

            await _store.SaveAsync(export);
            await ReloadListsAsync(export.AccountId);
            StatusMessage = $"Imported {export.Movies.Count} ratings from {export.AccountName}.";
        }
        catch (RatingsFileException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ErrorMessage = $"Could not read the file: {ex.Message}";
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelectedList))]
    private async Task DeleteListAsync()
    {
        var list = SelectedList!;

        var confirmed = await _dialogs.ConfirmAsync(
            "Delete imported list",
            $"Delete the list from {list.OwnerName}? Only the copy in TruffleBites is removed; " +
            "you can import the file again.",
            "Delete");

        if (!confirmed)
            return;

        try
        {
            await _store.DeleteAsync(list.AccountId);
            await ReloadListsAsync(null);
            StatusMessage = $"Deleted the list from {list.OwnerName}.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ErrorMessage = $"Could not delete the list: {ex.Message}";
        }
    }

    [RelayCommand]
    private void OpenDetails(ComparisonRowViewModel? row)
    {
        if (row is not null)
            _presenter.Show(row.ToSummary());
    }

    private async Task ReloadListsAsync(int? selectAccountId)
    {
        try
        {
            var all = await _store.LoadAllAsync();
            var wanted = selectAccountId ?? SelectedList?.AccountId;

            Lists = all.Select(e => new ImportedListViewModel(e)).ToList();
            _listsLoaded = true;

            SelectedList = Lists.FirstOrDefault(l => l.AccountId == wanted) ?? Lists.FirstOrDefault();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ErrorMessage = $"Could not read your imported lists: {ex.Message}";
        }
    }

    private async Task RebuildAsync()
    {
        var version = ++_rebuildVersion;

        SelectedRow = null;
        var list = SelectedList;
        if (list is null)
        {
            _allRows = [];
            SummaryLine1 = SummaryLine2 = SummaryLine3 = "";
            ApplyFilter();
            return;
        }

        IsLoading = true;
        ErrorMessage = null;
        try
        {
            if (_ratingsStale)
            {
                var mine = await _ratings.GetRatedMoviesAsync();
                if (version != _rebuildVersion) return; // a newer rebuild took over

                await _book.EnsureLoadedAsync();
                if (version != _rebuildVersion) return;

                // TMDB only knows half points; swap in the exact rating wherever one is remembered.
                _myRatings = mine.Select(m => m with { UserRating = _book.Effective(m.Id, m.UserRating) }).ToList();

                _ratingsStale = false;
            }

            if (!_watchlistLoaded)
            {
                try
                {
                    var onList = await _watchlist.GetWatchlistAsync();
                    if (version != _rebuildVersion) return;
                    _watchlistIds = onList.Select(m => m.Id).ToHashSet();
                    _watchlistLoaded = true;
                }
                catch (Exception ex)
                {
                    // Rows then show "Add" for everything, and the next rebuild tries again.
                    ErrorMessage = $"Could not load your watchlist: {ex.Message}";
                }
            }

            await _images.EnsureLoadedAsync();
            if (version != _rebuildVersion) return;

            var entries = RatingComparer.Compare(_myRatings, list.Export);

            _allRows = entries
                .OrderByDescending(e => e.Difference is { } d ? Math.Abs(d) : -1)
                .ThenBy(e => e.Title, StringComparer.CurrentCultureIgnoreCase)
                .Select(CreateRow)
                .ToList();

            UpdateSummary(entries, list.OwnerName);
            ApplyFilter();
            _ = LoadDetailsAsync(_allRows);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not load your ratings: {ex.Message}";
            _ratingsStale = true;
        }
        finally
        {
            if (version == _rebuildVersion)
                IsLoading = false;
        }
    }

    private ComparisonRowViewModel CreateRow(ComparisonEntry entry)
    {
        var row = new ComparisonRowViewModel(
    entry,
    entry.PosterUri ?? _images.PosterUri(entry.PosterPath),
    _watchlistIds.Contains(entry.MovieId),
    _ratingService,
    _ratingPicker,
    _watchlist);

        row.Rated += OnRowRated;
        row.WatchlistChanged += OnRowWatchlistChanged;
        row.Failed += message => { StatusMessage = null; ErrorMessage = message; };
        return row;
    }

    private void OnRowRated(ComparisonRowViewModel row, RatingOutcome outcome)
    {
        ErrorMessage = null;
        StatusMessage = $"Rated {row.Title}: {outcome.Summary}";

        // The summary and the filtered rows both depend on who has rated what.
        if (SelectedList is { } list)
            UpdateSummary(_allRows.Select(r => r.Entry).ToList(), list.OwnerName);
        ApplyFilter();

        // My ratings reloads next time it is shown (this page does too, which is harmless).
        _messenger.Send(new MovieRatedMessage(row.Id, outcome.Value));
    }

    private void OnRowWatchlistChanged(ComparisonRowViewModel row, bool onWatchlist)
    {
        ErrorMessage = null;
        StatusMessage = onWatchlist
            ? $"Added {row.Title} to your watchlist"
            : $"Removed {row.Title} from your watchlist";

        _messenger.Send(new WatchlistChangedMessage(row.Id, onWatchlist));
    }

    private void ApplyFilter()
    {
        IEnumerable<ComparisonRowViewModel> rows = _allRows;

        rows = SelectedFilter.Filter switch
        {
            ComparisonFilter.Both => rows.Where(r => r.Kind == ComparisonKind.Both),
            ComparisonFilter.OnlyTheirs => rows.Where(r => r.Kind == ComparisonKind.OnlyTheirs),
            ComparisonFilter.OnlyMine => rows.Where(r => r.Kind == ComparisonKind.OnlyMine),
            _ => rows
        };

        var text = SearchText.Trim();
        if (text.Length > 0)
            rows = rows.Where(r => r.Matches(text));

        Rows = rows.ToList();
        CountText = SelectedList is null ? "" : $"{Rows.Count} of {_allRows.Count} movies";
    }

    private void UpdateSummary(IReadOnlyList<ComparisonEntry> entries, string name)
    {
        var s = RatingComparer.Summarize(entries);

        SummaryLine1 = $"{s.InCommon} movies in common · {s.SameScore} with the same score";
        SummaryLine2 = s.InCommon == 0
            ? "No movies in common yet."
            : $"Average gap {s.MeanAbsoluteDifference:F1} · {Bias(s, name)}";
        SummaryLine3 = $"{s.OnlyTheirs} only {name} rated · {s.OnlyMine} only you rated";
    }

    private static string Bias(ComparisonSummary s, string name) => s.MeanDifference switch
    {
        > 0.05 => $"you rate {s.MeanDifference:F1} higher on average",
        < -0.05 => $"{name} rates {-s.MeanDifference:F1} higher on average",
        _ => "no overall lean either way"
    };

    private async Task LoadDetailsAsync(IReadOnlyList<ComparisonRowViewModel> rows)
    {
        _detailsCts?.Cancel();
        _detailsCts = new CancellationTokenSource();

        await _backfill.RunAsync(rows, text => DetailsProgress = text, _detailsCts.Token);
    }
}