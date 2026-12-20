using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Domain;

namespace TruffleBites.Core.Services;

public class PinnedPeopleBook(IPinnedPeopleStore store, PersonRole role)
{
    private List<PersonSummary> _people = [];
    private bool _loaded;

    public event Action? Changed;

    public IReadOnlyList<PersonSummary> People => _people
        .OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase)
        .ToList();

    public bool IsPinned(int personId) => _people.Any(p => p.Id == personId);

    public async Task EnsureLoadedAsync(CancellationToken ct = default)
    {
        if (_loaded)
            return;

        _people = (await store.LoadAsync(role, ct)).ToList();
        _loaded = true;
        Changed?.Invoke();
    }

    public async Task PinAsync(PersonSummary person, CancellationToken ct = default)
    {
        await EnsureLoadedAsync(ct);
        if (IsPinned(person.Id))
            return;

        var next = _people.Append(person).ToList();
        await store.SaveAsync(role, next, ct); // saved first: if it fails, nothing changes
        _people = next;
        Changed?.Invoke();
    }

    public async Task UnpinAsync(int personId, CancellationToken ct = default)
    {
        await EnsureLoadedAsync(ct);

        var next = _people.Where(p => p.Id != personId).ToList();
        if (next.Count == _people.Count)
            return;

        await store.SaveAsync(role, next, ct);
        _people = next;
        Changed?.Invoke();
    }
}

// Two named versions, so the container can tell them apart.
public sealed class ActorPins(IPinnedPeopleStore store) : PinnedPeopleBook(store, PersonRole.Actor);

public sealed class DirectorPins(IPinnedPeopleStore store) : PinnedPeopleBook(store, PersonRole.Director);