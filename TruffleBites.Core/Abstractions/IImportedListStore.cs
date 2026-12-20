using TruffleBites.Core.Domain;

namespace TruffleBites.Core.Abstractions;

public interface IImportedListStore
{
    Task<IReadOnlyList<RatingsExport>> LoadAllAsync(CancellationToken ct = default);

    /// <summary>Saves a list, replacing an earlier one from the same account.</summary>
    Task SaveAsync(RatingsExport export, CancellationToken ct = default);

    Task DeleteAsync(int accountId, CancellationToken ct = default);
}