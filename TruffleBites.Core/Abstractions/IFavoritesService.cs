using TruffleBites.Core.Domain;

namespace TruffleBites.Core.Abstractions;

public interface IFavoritesService
{
    Task<IReadOnlyList<MovieSummary>> GetFavoritesAsync(CancellationToken ct = default);
    Task AddAsync(int movieId, CancellationToken ct = default);
    Task RemoveAsync(int movieId, CancellationToken ct = default);
}