using TruffleBites.Core.Domain;

namespace TruffleBites.Core.Abstractions;

public interface IWatchlistService
{
    Task<IReadOnlyList<WatchlistMovie>> GetWatchlistAsync(CancellationToken ct = default);
    Task AddAsync(int movieId, CancellationToken ct = default);
    Task RemoveAsync(int movieId, CancellationToken ct = default);
}