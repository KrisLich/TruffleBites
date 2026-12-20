using TruffleBites.Core.Abstractions;

namespace TruffleBites.Core.Tests.Fakes;

internal sealed class FakeTagColorStore : ITagColorStore
{
    public Dictionary<int, string> Saved { get; } = new();

    public Task<IReadOnlyDictionary<int, string>> LoadAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyDictionary<int, string>>(new Dictionary<int, string>(Saved));

    public Task SaveAsync(IReadOnlyDictionary<int, string> colors, CancellationToken ct = default)
    {
        Saved.Clear();
        foreach (var pair in colors)
            Saved[pair.Key] = pair.Value;

        return Task.CompletedTask;
    }
}