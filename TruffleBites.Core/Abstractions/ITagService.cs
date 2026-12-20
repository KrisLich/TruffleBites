using TruffleBites.Core.Domain;

namespace TruffleBites.Core.Abstractions;

public interface ITagService
{
    Task<IReadOnlyList<TagContents>> LoadAllAsync(CancellationToken ct = default);
    Task<Tag> CreateAsync(string name, string? description, CancellationToken ct = default);
    Task DeleteAsync(int tagId, CancellationToken ct = default);
    Task AddMovieAsync(int tagId, int movieId, CancellationToken ct = default);
    Task RemoveMovieAsync(int tagId, int movieId, CancellationToken ct = default);
}