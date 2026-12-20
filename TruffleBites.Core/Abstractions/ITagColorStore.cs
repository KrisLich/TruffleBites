namespace TruffleBites.Core.Abstractions;

public interface ITagColorStore
{
    Task<IReadOnlyDictionary<int, string>> LoadAsync(CancellationToken ct = default);
    Task SaveAsync(IReadOnlyDictionary<int, string> colors, CancellationToken ct = default);
}