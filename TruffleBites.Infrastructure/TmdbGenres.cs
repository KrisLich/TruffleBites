using TMDbLib.Client;

namespace TruffleBites.Infrastructure;

public sealed class TmdbGenres(TMDbClient client)
{
    private IReadOnlyDictionary<int, string>? _byId;

    public async Task<IReadOnlyDictionary<int, string>> GetAsync(CancellationToken ct = default)
    {
        // Genres almost never change, so fetch them once per app run.
        _byId ??= (await client.GetMovieGenresAsync(cancellationToken: ct)).ToDictionary(g => g.Id, g => g.Name);
        return _byId;
    }

    public static IReadOnlyList<string> Resolve(IEnumerable<int> ids, IReadOnlyDictionary<int, string> byId) =>
        ids.Select(id => byId.GetValueOrDefault(id)).OfType<string>().ToList();
}