using TruffleBites.Core.Abstractions;

namespace TruffleBites.Core.Tests.Fakes;

internal sealed class FakeMovieRatingService : IMovieRatingService
{
    public List<(int MovieId, double Rating)> Rated { get; } = [];
    public List<int> Removed { get; } = [];
    public bool Fail { get; set; }

    public Task RateAsync(int movieId, double rating, CancellationToken ct = default)
    {
        if (Fail)
            throw new InvalidOperationException("TMDB refused");

        Rated.Add((movieId, rating));
        return Task.CompletedTask;
    }

    public Task RemoveRatingAsync(int movieId, CancellationToken ct = default)
    {
        Removed.Add(movieId);
        return Task.CompletedTask;
    }
}