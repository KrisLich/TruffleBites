using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Domain;

namespace TruffleBites.Core.Tests.Fakes;

internal sealed class FakeTagService(IReadOnlyList<TagContents> initial) : ITagService
{
    private int _nextId = 1000;

    /// <summary>Every call made, like "add:2:10" (tag 2, movie 10).</summary>
    public List<string> Calls { get; } = [];

    /// <summary>Makes any call whose text matches throw, to rehearse a TMDB failure.</summary>
    public Func<string, bool>? FailWhen { get; set; }

    public Task<IReadOnlyList<TagContents>> LoadAllAsync(CancellationToken ct = default)
    {
        Calls.Add("load");
        return Task.FromResult(initial);
    }

    public Task<Tag> CreateAsync(string name, string? description, CancellationToken ct = default)
    {
        Record($"create:{name}");
        return Task.FromResult(new Tag(_nextId++, name, description));
    }

    public Task DeleteAsync(int tagId, CancellationToken ct = default)
    {
        Record($"delete:{tagId}");
        return Task.CompletedTask;
    }

    public Task AddMovieAsync(int tagId, int movieId, CancellationToken ct = default)
    {
        Record($"add:{tagId}:{movieId}");
        return Task.CompletedTask;
    }

    public Task RemoveMovieAsync(int tagId, int movieId, CancellationToken ct = default)
    {
        Record($"remove:{tagId}:{movieId}");
        return Task.CompletedTask;
    }

    private void Record(string call)
    {
        Calls.Add(call);
        if (FailWhen?.Invoke(call) == true)
            throw new InvalidOperationException("refused");
    }
}