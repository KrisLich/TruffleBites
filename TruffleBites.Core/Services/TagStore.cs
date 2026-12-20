using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Domain;

namespace TruffleBites.Core.Services;

public sealed class TagStore(ITagService service, ITagColorStore colorStore)
{
    private const string DefaultDescription = "Tag created with TruffleBites";

    private sealed class Entry
    {
        public Entry(Tag tag, IEnumerable<MovieSummary> movies)
        {
            Tag = tag;
            Movies = movies.ToList();
            MovieIds = Movies.Select(m => m.Id).ToHashSet();
        }

        public Tag Tag { get; }
        public List<MovieSummary> Movies { get; }
        public HashSet<int> MovieIds { get; }
    }

    private Dictionary<int, string> _colors = new();
    private Dictionary<int, Entry> _entries = new();
    private Task? _loading;

    public bool IsLoaded { get; private set; }

    /// <summary>Raised after anything changes, so lists and columns can refresh.</summary>
    public event Action? Changed;

    public IReadOnlyList<Tag> Tags => _entries.Values
        .Select(e => e.Tag)
        .OrderBy(t => t.Name, StringComparer.CurrentCultureIgnoreCase)
        .ToList();

    public IReadOnlyList<Tag> TagsFor(int movieId) => _entries.Values
        .Where(e => e.MovieIds.Contains(movieId))
        .Select(e => e.Tag)
        .OrderBy(t => t.Name, StringComparer.CurrentCultureIgnoreCase)
        .ToList();

    public IReadOnlyList<MovieSummary> MoviesIn(int tagId) =>
    _entries.TryGetValue(tagId, out var entry) ? entry.Movies : [];

    public bool NameExists(string name) =>
        _entries.Values.Any(e => string.Equals(e.Tag.Name, name.Trim(), StringComparison.CurrentCultureIgnoreCase));

    public Task EnsureLoadedAsync(CancellationToken ct = default) =>
        IsLoaded ? Task.CompletedTask : RefreshAsync(ct);

    public async Task RefreshAsync(CancellationToken ct = default)
    {
        // Callers that arrive while a load is running share that load.
        _loading ??= LoadCoreAsync(ct);
        try
        {
            await _loading;
        }
        finally
        {
            _loading = null;
        }
    }

    private async Task LoadCoreAsync(CancellationToken ct)
    {
        var all = await service.LoadAllAsync(ct);
        _entries = all.ToDictionary(c => c.Tag.Id, c => new Entry(c.Tag, c.Movies));
        _colors = (await colorStore.LoadAsync(ct)).ToDictionary(p => p.Key, p => p.Value);
        IsLoaded = true;
        Changed?.Invoke();
    }

    public async Task<Tag> CreateAsync(string name, CancellationToken ct = default)
    {
        var tag = await service.CreateAsync(name.Trim(), DefaultDescription, ct);
        _entries[tag.Id] = new Entry(tag, []);
        Changed?.Invoke();
        return tag;
    }

    public async Task DeleteAsync(int tagId, CancellationToken ct = default)
    {
        await service.DeleteAsync(tagId, ct);
        _entries.Remove(tagId);
        if (_colors.Remove(tagId))
        {
            try
            {
                await colorStore.SaveAsync(_colors, ct);
            }
            catch (IOException)
            {
                // A leftover colour for a deleted tag is harmless.
            }
        }
        Changed?.Invoke();
    }

    public async Task RemoveMovieAsync(int tagId, int movieId, CancellationToken ct = default)
    {
        await service.RemoveMovieAsync(tagId, movieId, ct);

        if (_entries.TryGetValue(tagId, out var entry))
        {
            entry.Movies.RemoveAll(m => m.Id == movieId);
            entry.MovieIds.Remove(movieId);
        }
        Changed?.Invoke();
    }

    /// <summary>Makes the movie belong to exactly the given tags, adding and removing as needed.</summary>
    public async Task SetMovieTagsAsync(
        MovieSummary movie, IReadOnlyCollection<int> tagIds, CancellationToken ct = default)
    {
        var wanted = tagIds.ToHashSet();
        try
        {
            foreach (var entry in _entries.Values.ToList())
            {
                var has = entry.MovieIds.Contains(movie.Id);
                var wants = wanted.Contains(entry.Tag.Id);

                if (wants && !has)
                {
                    await service.AddMovieAsync(entry.Tag.Id, movie.Id, ct);
                    entry.Movies.Add(movie);
                    entry.MovieIds.Add(movie.Id);
                }
                else if (!wants && has)
                {
                    await service.RemoveMovieAsync(entry.Tag.Id, movie.Id, ct);
                    entry.Movies.RemoveAll(m => m.Id == movie.Id);
                    entry.MovieIds.Remove(movie.Id);
                }
            }
        }
        finally
        {
            Changed?.Invoke(); // show whatever did succeed, even if a later call failed
        }
    }

    /// <summary>The colour chosen for the tag, or a stable default.</summary>
    public TagColorOption ColorFor(int tagId) =>
        _colors.TryGetValue(tagId, out var key) && TagPalette.Find(key) is { } chosen
            ? chosen
            : TagPalette.DefaultFor(tagId);

    public async Task SetColorAsync(int tagId, string colorKey, CancellationToken ct = default)
    {
        if (TagPalette.Find(colorKey) is null || !_entries.ContainsKey(tagId))
            return;

        _colors[tagId] = colorKey;
        Changed?.Invoke(); // show it straight away; saving follows

        await colorStore.SaveAsync(_colors, ct);
    }
}