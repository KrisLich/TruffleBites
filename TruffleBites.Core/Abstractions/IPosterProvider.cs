using TruffleBites.Core.Domain;

namespace TruffleBites.Core.Abstractions;

public interface IPosterProvider
{
    Task<IReadOnlyList<PosterImage>> GetPostersAsync(int movieId, CancellationToken ct = default);
}