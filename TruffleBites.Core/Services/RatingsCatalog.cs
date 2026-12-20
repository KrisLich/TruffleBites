using TruffleBites.Core.Abstractions;

namespace TruffleBites.Core.Services;

/// <summary>Your ratings, loaded once per login and shared by whoever needs to look movies up.</summary>
public sealed class RatingsCatalog(IRatedMoviesProvider provider, PreciseRatingBook book)
{
    private Dictionary<int, double> _ratings = new();
    private Task? _loading;

    public bool IsLoaded { get; private set; }

    public double? RatingOf(int movieId) => _ratings.TryGetValue(movieId, out var rating) ? rating : null;

    /// <summary>Marks the data as out of date; the next EnsureLoadedAsync fetches it again.</summary>
    public void Invalidate() => IsLoaded = false;

    public Task EnsureLoadedAsync(CancellationToken ct = default) =>
        IsLoaded ? Task.CompletedTask : RefreshAsync(ct);

    public async Task RefreshAsync(CancellationToken ct = default)
    {
        // Callers that arrive while a load is running share that load.
        _loading ??= LoadCoreAsync(ct);
        try
        {
            await _loading;
        }
        finally
        {
            _loading = null;
        }
    }

    private async Task LoadCoreAsync(CancellationToken ct)
    {
        var movies = await provider.GetRatedMoviesAsync(ct);
        await book.EnsureLoadedAsync(ct);

        var fresh = new Dictionary<int, double>();
        foreach (var movie in movies)
            fresh[movie.Id] = book.Effective(movie.Id, movie.UserRating);

        _ratings = fresh;
        IsLoaded = true;
    }
}