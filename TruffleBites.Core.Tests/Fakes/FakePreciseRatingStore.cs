using TruffleBites.Core.Abstractions;

namespace TruffleBites.Core.Tests.Fakes;

internal sealed class FakePreciseRatingStore(Dictionary<int, double>? initial = null) : IPreciseRatingStore
{
    public Dictionary<int, double> Data { get; } = initial ?? new();
    public bool FailSave { get; set; }

    public Task<IReadOnlyDictionary<int, double>> LoadAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyDictionary<int, double>>(new Dictionary<int, double>(Data));

    public Task SaveAsync(IReadOnlyDictionary<int, double> ratings, CancellationToken ct = default)
    {
        if (FailSave)
            throw new IOException("disk full");

        Data.Clear();
        foreach (var pair in ratings)
            Data[pair.Key] = pair.Value;

        return Task.CompletedTask;
    }
}