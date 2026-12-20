using TruffleBites.Core.Domain;

namespace TruffleBites.Core.Abstractions;

public interface IPinnedPeopleStore
{
    Task<IReadOnlyList<PersonSummary>> LoadAsync(PersonRole role, CancellationToken ct = default);
    Task SaveAsync(PersonRole role, IReadOnlyList<PersonSummary> people, CancellationToken ct = default);
}