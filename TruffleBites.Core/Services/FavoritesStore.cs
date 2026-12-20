using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Domain;

namespace TruffleBites.Core.Services;

public sealed class FavoritesStore(IFavoritesService service)
{
    private readonly Dictionary<int, MovieSummary> _byId = new();
    private Task? _loading;

    public bool IsLoaded { get; private set; }

    /// <summary>Raised after anything changes, so hearts and the Favorites page can refresh.</summary>
    public event Action? Changed;

    public IReadOnlyList<MovieSummary> Favorites => _byId.Values
        .OrderBy(m => m.Title, StringComparer.CurrentCultureIgnoreCase)
        .ToList();

    public bool IsFavorite(int movieId) => _byId.ContainsKey(movieId);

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
        var all = await service.GetFavoritesAsync(ct);

        _byId.Clear();
        foreach (var movie in all)
            _byId[movie.Id] = movie;

        IsLoaded = true;
        Changed?.Invoke();
    }

    public async Task AddAsync(MovieSummary movie, CancellationToken ct = default)
    {
        await service.AddAsync(movie.Id, ct);
        _byId[movie.Id] = movie;
        Changed?.Invoke();
    }

    public async Task RemoveAsync(int movieId, CancellationToken ct = default)
    {
        await service.RemoveAsync(movieId, ct);
        _byId.Remove(movieId);
        Changed?.Invoke();
    }

    public Task ToggleAsync(MovieSummary movie, CancellationToken ct = default) =>
        IsFavorite(movie.Id) ? RemoveAsync(movie.Id, ct) : AddAsync(movie, ct);
}