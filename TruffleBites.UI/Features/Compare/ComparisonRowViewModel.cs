using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Domain;
using TruffleBites.Core.Services;
using TruffleBites.UI.Features.Ratings;
using TruffleBites.UI.Shared;

namespace TruffleBites.UI.Features.Compare;

public enum DifferenceKind { None, Equal, Higher, Lower }

public sealed partial class ComparisonRowViewModel : MovieItemViewModel
{
    private readonly RatingManager _ratings;
    private readonly IRatingPicker _picker;
    private readonly IWatchlistService _watchlist;

    public ComparisonRowViewModel(
        ComparisonEntry entry,
        Uri? posterUri,
        bool isOnWatchlist,
        RatingManager ratings,
        IRatingPicker picker,
        IWatchlistService watchlist)
        : base(new MovieSummary(
            entry.MovieId, entry.Title, entry.Year, [], entry.CommunityRating ?? 0, entry.MyRating, posterUri))
    {
        Entry = entry;
        _ratings = ratings;
        _picker = picker;
        _watchlist = watchlist;
        _isOnWatchlist = isOnWatchlist;
    }

    public event Action<ComparisonRowViewModel, RatingOutcome>? Rated;
    public event Action<ComparisonRowViewModel, bool>? WatchlistChanged;
    public event Action<string>? Failed;

    public ComparisonEntry Entry { get; private set; }

    public ComparisonKind Kind => Entry.Kind;

    public bool CanRate => Entry.MyRating is null;
    public bool IsRated => !CanRate;

    public string TheirRatingText => Format(Entry.TheirRating);
    public string MyRatingText => Format(Entry.MyRating);

    // Sorting by the size of the gap is more useful than sorting by its sign.
    public double? AbsDifference => Entry.Difference is { } d ? Math.Abs(d) : null;
    public double? TheirRating => Entry.TheirRating;
    public double? MyRating => Entry.MyRating;

    public string DifferenceText => Entry.Difference switch
    {
        null => "",
        0 => "=",
        { } d => d.ToString("+0.0;-0.0")
    };

    public DifferenceKind DifferenceKind => Entry.Difference switch
    {
        null => DifferenceKind.None,
        0 => DifferenceKind.Equal,
        > 0 => DifferenceKind.Higher,
        _ => DifferenceKind.Lower
    };

    // The details window should show the rating as it is now.
    public override MovieSummary ToSummary() => Summary with { UserRating = Entry.MyRating };

    [RelayCommand]
    private async Task RateAsync()
    {
        if (!CanRate)
            return;

        var picked = _picker.Pick(Title, null);
        if (picked is not { } value)
            return;

        try
        {
            var outcome = await _ratings.RateAsync(Id, value);

            Entry = Entry with { MyRating = outcome.Value };
            OnPropertyChanged(string.Empty); // the whole row changes: rating, difference, colours, buttons
            Rated?.Invoke(this, outcome);
        }
        catch (Exception ex)
        {
            Failed?.Invoke($"Could not save the rating for {Title}: {ex.Message}");
        }
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(WatchlistToolTip))]
    private bool _isOnWatchlist;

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

    private static string Format(double? rating) => rating is { } r ? r.ToString("0.0") : "";
}