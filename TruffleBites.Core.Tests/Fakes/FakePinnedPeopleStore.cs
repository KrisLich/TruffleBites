using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Domain;

namespace TruffleBites.Core.Tests.Fakes;

internal sealed class FakePinnedPeopleStore : IPinnedPeopleStore
{
    public Dictionary<PersonRole, List<PersonSummary>> Data { get; } = new();
    public bool FailSave { get; set; }

    public Task<IReadOnlyList<PersonSummary>> LoadAsync(PersonRole role, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<PersonSummary>>(
            Data.TryGetValue(role, out var list) ? list.ToList() : []);

    public Task SaveAsync(PersonRole role, IReadOnlyList<PersonSummary> people, CancellationToken ct = default)
    {
        if (FailSave)
            throw new IOException("disk full");

        Data[role] = people.ToList();
        return Task.CompletedTask;
    }
}