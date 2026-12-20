using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Domain;
using TruffleBites.UI.Shared;

namespace TruffleBites.UI.Features.People;

public sealed partial class PersonMovieRowViewModel : MovieItemViewModel
{
    private readonly IWatchlistService _watchlist;

    public PersonMovieRowViewModel(
    PersonCredit credit, Uri? posterUri, double? myRating, bool onWatchlist, IWatchlistService watchlist)
    : base(new MovieSummary(
        credit.MovieId, credit.Title, credit.ReleaseDate?.Year, [], credit.VoteAverage, myRating, posterUri))
    {
        _watchlist = watchlist;
        Character = credit.Character ?? "";
        MyRating = myRating;
        Popularity = credit.Popularity;
        VoteCount = credit.VoteCount;
        _isOnWatchlist = onWatchlist;
    }

    public event Action<PersonMovieRowViewModel, bool>? WatchlistChanged;
    public event Action<string>? Failed;

    public string Character { get; }
    public double? MyRating { get; }
    public string MyRatingText => MyRating is { } rating ? rating.ToString("0.0") : "";

    public bool IsSeen => MyRating is not null;

    // Once you've rated a movie, the watchlist no longer matters for it.
    public bool CanToggleWatchlist => !IsSeen;

    public double Popularity { get; }
    public int VoteCount { get; }

    public string TmdbRatingText => CommunityRating > 0 ? CommunityRating.ToString("0.0") : "";
    public string TmdbRatingToolTip => VoteCount > 0 ? $"{VoteCount:N0} votes on TMDB" : "No votes yet";
    public string PopularityText => Popularity > 0 ? Popularity.ToString("0.0") : "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Status), nameof(StatusText), nameof(WatchlistToolTip))]
    private bool _isOnWatchlist;

    public MovieStatus Status =>
        IsSeen ? MovieStatus.Seen : IsOnWatchlist ? MovieStatus.OnWatchlist : MovieStatus.NotSeen;

    public string StatusText => Status switch
    {
        MovieStatus.Seen => "Seen",
        MovieStatus.OnWatchlist => "On watchlist",
        _ => "Not seen"
    };

    public string WatchlistToolTip => IsOnWatchlist ? "Remove from watchlist" : "Add to watchlist";

    /// <summary>Called when the watchlist changed somewhere else in the app.</summary>
    public void SetWatchlist(bool value) => IsOnWatchlist = value;

    [RelayCommand]
    private async Task ToggleWatchlistAsync()
    {
        var target = !IsOnWatchlist;
        try
        {
            if (target)
                await _watchlist.AddAsync(Id);
            else
                await _watchlist.RemoveAsync(Id);

            IsOnWatchlist = target;
            WatchlistChanged?.Invoke(this, target);
        }
        catch (Exception ex)
        {
            Failed?.Invoke($"Could not update the watchlist for {Title}: {ex.Message}");
        }
    }
}