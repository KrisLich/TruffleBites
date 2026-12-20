using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using System.DirectoryServices;
using System.IO;
using System.Runtime.CompilerServices;
using TMDbLib.Objects.Search;
using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Domain;
using TruffleBites.Core.Services;
using TruffleBites.UI.Features.Movies;
using TruffleBites.UI.Messages;

namespace TruffleBites.UI.Features.People;

public abstract partial class FilmographyViewModel : ObservableObject,
    IRecipient<MovieRatedMessage>, IRecipient<RatingsChangedMessage>, IRecipient<WatchlistChangedMessage>
{
    private static readonly IReadOnlyList<StatusFilterOption> FilterChoices =
    [
        new(StatusFilter.All, "All movies"),
        new(StatusFilter.Seen, "Seen"),
        new(StatusFilter.NotSeen, "Not seen yet"),
        new(StatusFilter.OnWatchlist, "On my watchlist")
    ];

    private readonly IPeopleService _people;
    private readonly RatingsCatalog _catalog;
    private readonly IWatchlistService _watchlist;
    private readonly PinnedPeopleBook _pins;
    private readonly IImageUrls _images;
    private readonly IMovieDetailsPresenter _presenter;
    private readonly IMessenger _messenger;

    private List<PersonCredit> _credits = [];
    private List<PersonCredit> _baseCredits = [];
    private HashSet<int> _watchlistIds = [];
    private int? _loadedPersonId;
    private bool _watchlistLoaded;
    private bool _pinsLoaded;
    private bool _libraryChanged;
    private int _openVersion;

    protected FilmographyViewModel(
        FilmographyConfig config,
        IPeopleService people,
        PinnedPeopleBook pins,
        RatingsCatalog catalog,
        IWatchlistService watchlist,
        IImageUrls images,
        IMovieDetailsPresenter presenter,
        IMessenger messenger)
    {
        Config = config;
        _people = people;
        _pins = pins;
        _catalog = catalog;
        _watchlist = watchlist;
        _images = images;
        _presenter = presenter;
        _messenger = messenger;

        _selectedStatusFilter = FilterChoices[0];
        _pins.Changed += OnPinsChanged;
        messenger.RegisterAll(this);
    }

    public FilmographyConfig Config { get; }
    public IReadOnlyList<StatusFilterOption> StatusFilters => FilterChoices;

    // --- Left side: search and pinned ---

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SearchCommand))]
    private string _searchText = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowSearchSection))]
    private IReadOnlyList<PersonListItemViewModel> _searchResults = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowSearchSection))]
    private string? _searchMessage;

    [ObservableProperty]
    private PersonListItemViewModel? _selectedResult;

    [ObservableProperty]
    private IReadOnlyList<PersonListItemViewModel> _pinned = [];

    [ObservableProperty]
    private PersonListItemViewModel? _selectedPinned;

    public bool ShowSearchSection => SearchResults.Count > 0 || SearchMessage is not null;

    // --- Right side: the chosen person ---

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPerson), nameof(HasNoPerson), nameof(PersonName), nameof(PersonPhotoUri),
        nameof(IsCurrentPinned), nameof(PinButtonText))]
    [NotifyCanExecuteChangedFor(nameof(TogglePinCommand))]
    private PersonSummary? _currentPerson;

    [ObservableProperty]
    private IReadOnlyList<PersonMovieRowViewModel> _movies = [];

    [ObservableProperty]
    private PersonMovieRowViewModel? _selectedMovie;

    [ObservableProperty]
    private StatusFilterOption _selectedStatusFilter;

    [ObservableProperty]
    private bool _includeAppearancesAsSelf;

    [ObservableProperty]
    private bool _includeUnreleased;

    [ObservableProperty]
    private double _percent;

    [ObservableProperty]
    private string _percentText = "";

    [ObservableProperty]
    private string _progressText = "";

    [ObservableProperty]
    private string _extraText = "";

    [ObservableProperty]
    private string _countText = "";

    [ObservableProperty]
    private bool _isLoadingPerson;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private string? _statusMessage;

    public bool HasPerson => CurrentPerson is not null;
    public bool HasNoPerson => !HasPerson;
    public string PersonName => CurrentPerson?.Name ?? "";
    public Uri? PersonPhotoUri => CurrentPerson is null ? null : _images.ProfileUri(CurrentPerson.ProfilePath);
    public bool IsCurrentPinned => CurrentPerson is { } person && _pins.IsPinned(person.Id);
    public string PinButtonText => IsCurrentPinned ? "Unpin" : "Pin";

    // --- Reacting to changes ---

    public void Receive(MovieRatedMessage message) => OnRatingsChanged();
    public void Receive(RatingsChangedMessage message) => OnRatingsChanged();

    public void Receive(WatchlistChangedMessage message) =>
        ApplyWatchlistChange(message.MovieId, message.IsOnWatchlist);

    private void OnRatingsChanged()
    {
        _catalog.Invalidate();
        _libraryChanged = true;
    }

    partial void OnSelectedPinnedChanged(PersonListItemViewModel? value)
    {
        if (value is null)
            return;

        SelectedResult = null;
        _ = OpenAsync(value.Person);
    }

    partial void OnSelectedResultChanged(PersonListItemViewModel? value)
    {
        if (value is null)
            return;

        SelectedPinned = null;
        _ = OpenAsync(value.Person);
    }

    partial void OnSelectedStatusFilterChanged(StatusFilterOption value) => ApplyFilters();
    partial void OnIncludeAppearancesAsSelfChanged(bool value) => Rebuild();
    partial void OnIncludeUnreleasedChanged(bool value) => Rebuild();

    // --- Loading ---

    /// <summary>Called whenever the page is shown.</summary>
    public async Task EnsureFreshAsync()
    {
        if (!_pinsLoaded)
        {
            _pinsLoaded = true;
            try
            {
                await _images.EnsureLoadedAsync();
                await _pins.EnsureLoadedAsync();
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Could not load your pinned list: {ex.Message}";
            }
            OnPinsChanged();
        }

        // You rated something elsewhere since this person was loaded: bring the progress up to date.
        if (_libraryChanged && _loadedPersonId is not null)
        {
            _libraryChanged = false;
            IsLoadingPerson = true;
            try
            {
                await _catalog.EnsureLoadedAsync();
                Rebuild();
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Could not refresh your ratings: {ex.Message}";
                _libraryChanged = true;
            }
            finally
            {
                IsLoadingPerson = false;
            }
        }
    }

    [RelayCommand(CanExecute = nameof(CanSearch))]
    private async Task SearchAsync()
    {
        SearchMessage = null;
        try
        {
            var found = await _people.SearchAsync(SearchText.Trim(), Config.Role);

            SearchResults = found
                .Select(p => new PersonListItemViewModel(p, _images.ProfileUri(p.ProfilePath)))
                .ToList();

            SearchMessage = found.Count == 0 ? "No people found." : null;
        }
        catch (Exception ex)
        {
            SearchResults = [];
            SearchMessage = $"Search failed: {ex.Message}";
        }
    }

    private bool CanSearch() => !string.IsNullOrWhiteSpace(SearchText);

    private async Task OpenAsync(PersonSummary person)
    {
        if (_loadedPersonId == person.Id)
            return; // already showing them (re-selecting after a pin change lands here)

        var version = ++_openVersion;

        CurrentPerson = person;
        _loadedPersonId = null;
        _credits = [];
        _baseCredits = [];
        Movies = [];
        ResetStats();

        IsLoadingPerson = true;
        ErrorMessage = null;
        StatusMessage = null;
        try
        {
            await _images.EnsureLoadedAsync();
            await EnsureLibraryAsync();
            _libraryChanged = false; // the library was just brought up to date

            var profile = await _people.GetFilmographyAsync(person.Id, Config.Role);
            if (version != _openVersion)
                return; // someone else was opened meanwhile

            _credits = profile.Credits.ToList();
            _loadedPersonId = person.Id;
            Rebuild();
        }
        catch (Exception ex)
        {
            if (version == _openVersion)
                ErrorMessage = $"Could not load {person.Name}: {ex.Message}";
        }
        finally
        {
            if (version == _openVersion)
                IsLoadingPerson = false;
        }
    }

    private async Task EnsureLibraryAsync()
    {
        await _catalog.EnsureLoadedAsync();

        if (!_watchlistLoaded)
        {
            var onList = await _watchlist.GetWatchlistAsync();
            _watchlistIds = onList.Select(m => m.Id).ToHashSet();
            _watchlistLoaded = true;
        }
    }

    // --- Building what's on screen ---

    private void Rebuild()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        _baseCredits = _credits
            .Where(c => IncludeAppearancesAsSelf || !c.IsSelf)
            .Where(c => IncludeUnreleased || FilmographyAnalyzer.IsReleased(c, today))
            .ToList();

        UpdateStats();
        ApplyFilters();
    }

    private void UpdateStats()
    {
        var stats = FilmographyAnalyzer.Compute(_baseCredits, _catalog.RatingOf, _watchlistIds.Contains);

        Percent = stats.Percent;
        PercentText = $"{stats.Percent:0}%";

        if (stats.Total == 0)
        {
            ProgressText = "No movies to count.";
            ExtraText = "";
            return;
        }

        ProgressText = $"You've seen {stats.Seen} of {stats.Total} movies";

        var parts = new List<string>();
        if (stats.OnWatchlist > 0)
            parts.Add($"{stats.OnWatchlist} on your watchlist");
        if (stats.AverageRating is { } average)
            parts.Add($"your average rating for them: {average:0.0}");
        ExtraText = string.Join("  ·  ", parts);
    }

    private void ResetStats()
    {
        Percent = 0;
        PercentText = "";
        ProgressText = "";
        ExtraText = "";
        CountText = "";
    }

    private void ApplyFilters()
    {
        IEnumerable<PersonCredit> credits = _baseCredits;

        credits = SelectedStatusFilter.Filter switch
        {
            StatusFilter.Seen => credits.Where(c => _catalog.RatingOf(c.MovieId) is not null),
            StatusFilter.NotSeen => credits.Where(c => _catalog.RatingOf(c.MovieId) is null),
            StatusFilter.OnWatchlist => credits.Where(c =>
                _catalog.RatingOf(c.MovieId) is null && _watchlistIds.Contains(c.MovieId)),
            _ => credits
        };

        SelectedMovie = null;
        Movies = credits
            .OrderByDescending(c => c.ReleaseDate ?? DateOnly.MinValue)
            .ThenBy(c => c.Title, StringComparer.CurrentCultureIgnoreCase)
            .Select(CreateRow)
            .ToList();

        CountText = Movies.Count == 1 ? "1 movie shown" : $"{Movies.Count} movies shown";
    }

    private PersonMovieRowViewModel CreateRow(PersonCredit credit)
    {
        var row = new PersonMovieRowViewModel(
            credit,
            _images.PosterUri(credit.PosterPath),
            _catalog.RatingOf(credit.MovieId),
            _watchlistIds.Contains(credit.MovieId),
            _watchlist);

        row.WatchlistChanged += OnRowWatchlistChanged;
        row.Failed += message => { StatusMessage = null; ErrorMessage = message; };
        return row;
    }

    private void OnRowWatchlistChanged(PersonMovieRowViewModel row, bool onWatchlist)
    {
        ErrorMessage = null;
        StatusMessage = onWatchlist
            ? $"Added {row.Title} to your watchlist"
            : $"Removed {row.Title} from your watchlist";

        ApplyWatchlistChange(row.Id, onWatchlist);
        _messenger.Send(new WatchlistChangedMessage(row.Id, onWatchlist));
    }

    private void ApplyWatchlistChange(int movieId, bool onWatchlist)
    {
        if (onWatchlist)
            _watchlistIds.Add(movieId);
        else
            _watchlistIds.Remove(movieId);

        foreach (var row in Movies.Where(r => r.Id == movieId))
            row.SetWatchlist(onWatchlist);

        if (_baseCredits.Count > 0)
            UpdateStats();

        // The "on my watchlist" filter may now include or exclude this movie.
        if (SelectedStatusFilter.Filter == StatusFilter.OnWatchlist)
            ApplyFilters();
    }

    // --- Pinning ---

    private void OnPinsChanged()
    {
        Pinned = _pins.People
            .Select(p => new PersonListItemViewModel(p, _images.ProfileUri(p.ProfilePath)))
            .ToList();

        // Keep the current person highlighted (opening them again is skipped, they're already loaded).
        SelectedPinned = Pinned.FirstOrDefault(p => p.Id == CurrentPerson?.Id);

        OnPropertyChanged(nameof(IsCurrentPinned));
        OnPropertyChanged(nameof(PinButtonText));
    }

    [RelayCommand(CanExecute = nameof(HasPerson))]
    private async Task TogglePinAsync()
    {
        var person = CurrentPerson!;
        try
        {
            if (_pins.IsPinned(person.Id))
                await _pins.UnpinAsync(person.Id);
            else
                await _pins.PinAsync(person);

            ErrorMessage = null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ErrorMessage = $"Could not save your pinned list: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task UnpinAsync(PersonListItemViewModel? item)
    {
        if (item is null)
            return;

        try
        {
            await _pins.UnpinAsync(item.Id);
            ErrorMessage = null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ErrorMessage = $"Could not save your pinned list: {ex.Message}";
        }
    }

    [RelayCommand]
    private void OpenDetails(PersonMovieRowViewModel? row)
    {
        if (row is not null)
            _presenter.Show(row.ToSummary());
    }
}