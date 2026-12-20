using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TruffleBites.Core.Domain;
using TruffleBites.Core.Services;
using TruffleBites.UI.Shared;

namespace TruffleBites.UI.Features.Movies;

public sealed partial class MovieRowViewModel : MovieItemViewModel
{
    private readonly RatingManager _ratings;

    public MovieRowViewModel(RatedMovie movie, RatingManager ratings) : base(movie.ToSummary())
    {
        _ratings = ratings;
        _userRating = movie.UserRating;
    }

    public event Action<MovieRowViewModel>? Removed;
    public event Action<string>? Failed;
    public event Action<string>? Saved;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UserRatingText))]
    private double _userRating;

    public string UserRatingText => UserRating.ToString("0.0");

    // The details window should show the rating as it is now, not as it was at load time.
    public override MovieSummary ToSummary() => Summary with { UserRating = UserRating };

    public async Task ChangeRatingAsync(double newRating)
    {
        try
        {
            var outcome = await _ratings.RateAsync(Id, newRating);
            UserRating = outcome.Value;
            Saved?.Invoke($"Saved {Title}: {outcome.Summary}");
        }
        catch (Exception ex)
        {
            Failed?.Invoke($"Could not save the rating for {Title}: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task RemoveAsync()
    {
        try
        {
            await _ratings.RemoveAsync(Id);
            Removed?.Invoke(this);
        }
        catch (Exception ex)
        {
            Failed?.Invoke($"Could not remove {Title}: {ex.Message}");
        }
    }
}