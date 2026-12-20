using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Domain;

namespace TruffleBites.Core.Services;

/// <summary>Remembers the exact ratings (like 4.6) that TMDB can only store as half points.</summary>
public sealed class PreciseRatingBook(IPreciseRatingStore store)
{
    private Dictionary<int, double> _values = new();
    private bool _loaded;

    public async Task EnsureLoadedAsync(CancellationToken ct = default)
    {
        if (_loaded)
            return;

        _values = (await store.LoadAsync(ct)).ToDictionary(p => p.Key, p => p.Value);
        _loaded = true;
    }

    /// <summary>
    /// The exact rating, but only while it still rounds to what TMDB has. If the rating was changed
    /// somewhere else (the TMDB website, say), the remembered value is stale and TMDB's value wins.
    /// </summary>
    public double Effective(int movieId, double tmdbRating) =>
        _values.TryGetValue(movieId, out var precise) && RatingScale.ToTmdb(precise) == tmdbRating
            ? precise
            : tmdbRating;

    /// <summary>Returns false if the value could not be written to disk (it is still kept for this session).</summary>
    public async Task<bool> SetAsync(int movieId, double precise, CancellationToken ct = default)
    {
        await EnsureLoadedAsync(ct);

        bool changed;
        if (RatingScale.IsValid(precise))
        {
            // A half point is exactly what TMDB stores, so there is nothing extra to remember.
            changed = _values.Remove(movieId);
        }
        else
        {
            changed = !_values.TryGetValue(movieId, out var existing) || existing != precise;
            _values[movieId] = precise;
        }

        return !changed || await TrySaveAsync(ct);
    }

    public async Task ClearAsync(int movieId, CancellationToken ct = default)
    {
        await EnsureLoadedAsync(ct);

        if (_values.Remove(movieId))
            await TrySaveAsync(ct);
    }

    private async Task<bool> TrySaveAsync(CancellationToken ct)
    {
        try
        {
            await store.SaveAsync(_values, ct);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}