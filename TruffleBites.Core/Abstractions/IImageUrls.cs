namespace TruffleBites.Core.Abstractions;

public interface IImageUrls
{
    Task EnsureLoadedAsync(CancellationToken ct = default);
    Uri? PosterUri(string? posterPath);
    Uri? ProfileUri(string? path);
}