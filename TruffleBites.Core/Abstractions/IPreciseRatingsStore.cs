namespace TruffleBites.Core.Abstractions;

public interface IPreciseRatingStore
{
    Task<IReadOnlyDictionary<int, double>> LoadAsync(CancellationToken ct = default);
    Task SaveAsync(IReadOnlyDictionary<int, double> ratings, CancellationToken ct = default);
}