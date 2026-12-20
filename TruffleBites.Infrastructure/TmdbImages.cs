using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using TMDbLib.Client;
using TruffleBites.Core.Abstractions;

namespace TruffleBites.Infrastructure;

public sealed class TmdbImages(TMDbClient client) : IImageUrls
{
    private const string PosterSize = "w154";
    private bool _loaded;

    public async Task EnsureLoadedAsync(CancellationToken ct = default)
    {
        // TMDB publishes its image base URL and sizes in a config endpoint.
        if (_loaded)
            return;

        await client.GetConfigAsync();
        _loaded = true;
    }

    public Uri? PosterUri(string? posterPath) =>
        posterPath is null ? null : client.GetImageUrl(PosterSize, posterPath, useSsl: true);

    private const string LargePosterSize = "w780";
    private const string ProfileSize = "w185";

    public Uri? LargePosterUri(string? path) =>
        path is null ? null : client.GetImageUrl(LargePosterSize, path, useSsl: true);

    /// <summary>Used for actors' photos and for TMDB profile pictures.</summary>
    public Uri? ProfileUri(string? path) =>
        path is null ? null : client.GetImageUrl(ProfileSize, path, useSsl: true);

    //// d=404 makes Gravatar answer "not found" instead of a generic silhouette,
    //// so users without one keep our own placeholder.
    //public static Uri GravatarUri(string hash) => new($"https://www.gravatar.com/avatar/{hash}?s=128&d=404");

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(5) };

    /// <summary>Returns the Gravatar URL only if that Gravatar actually exists.</summary>
    public static async Task<Uri?> GravatarUriIfExistsAsync(string hash, CancellationToken ct = default)
    {
        var uri = new Uri($"https://www.gravatar.com/avatar/{hash}?s=128&d=404");
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Head, uri);
            using var response = await Http.SendAsync(request, ct);
            return response.IsSuccessStatusCode ? uri : null;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return null; // offline or slow: just fall back to the placeholder
        }
    }

    private const string GalleryThumbnailSize = "w342";

    public Uri PosterThumbnailUrl(string path) => client.GetImageUrl(GalleryThumbnailSize, path, useSsl: true);

    /// <summary>The untouched full-resolution file.</summary>
    public Uri OriginalUrl(string path) => client.GetImageUrl("original", path, useSsl: true);
}