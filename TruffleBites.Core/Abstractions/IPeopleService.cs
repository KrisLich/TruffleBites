using TruffleBites.Core.Domain;

namespace TruffleBites.Core.Abstractions;

public interface IPeopleService
{
    Task<IReadOnlyList<PersonSummary>> SearchAsync(string query, PersonRole role, CancellationToken ct = default);
    Task<PersonProfile> GetFilmographyAsync(int personId, PersonRole role, CancellationToken ct = default);
}