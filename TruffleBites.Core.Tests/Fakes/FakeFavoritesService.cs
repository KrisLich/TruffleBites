using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Domain;

namespace TruffleBites.Core.Tests.Fakes;

internal sealed class FakeFavoritesService(params MovieSummary[] initial) : IFavoritesService
{
    public List<MovieSummary> Stored { get; } = [.. initial];
    public bool Fail { get; set; }

    public Task<IReadOnlyList<MovieSummary>> GetFavoritesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<MovieSummary>>(Stored.ToList());

    public Task AddAsync(int movieId, CancellationToken ct = default) =>
        Fail ? throw new InvalidOperationException("refused") : Task.CompletedTask;

    public Task RemoveAsync(int movieId, CancellationToken ct = default) =>
        Fail ? throw new InvalidOperationException("refused") : Task.CompletedTask;
}