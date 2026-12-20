using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Domain;

namespace TruffleBites.Infrastructure;

public sealed class CachedMovieDetailsProvider(IMovieDetailsProvider inner)
    : IMovieDetailsProvider, IMovieDetailsCache
{
    private static readonly string CacheRoot = Path.Combine(AppPaths.DataFolder, "cache");
    private static readonly string CacheDirectory = Path.Combine(CacheRoot, "movies-v2");

    static CachedMovieDetailsProvider()
    {
        // Version 1 entries have no tagline and point at smaller posters; drop them once.
        try
        {
            var old = Path.Combine(CacheRoot, "movies");
            if (Directory.Exists(old))
                Directory.Delete(old, recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Best effort.
        }
    }

    private static readonly TimeSpan MaxAge = TimeSpan.FromDays(30);

    private readonly ConcurrentDictionary<int, MovieDetails> _memory = new();

    public async Task<MovieDetails> GetDetailsAsync(int movieId, CancellationToken ct = default)
    {
        if (_memory.TryGetValue(movieId, out var inMemory))
            return inMemory;

        var fromDisk = await TryReadAsync(movieId, ct);
        if (fromDisk is not null)
        {
            _memory[movieId] = fromDisk;
            return fromDisk;
        }

        var fresh = await inner.GetDetailsAsync(movieId, ct);
        _memory[movieId] = fresh;
        await TryWriteAsync(fresh, ct);
        return fresh;
    }

    private static string PathFor(int movieId) => Path.Combine(CacheDirectory, $"{movieId}.json");

    private static async Task<MovieDetails?> TryReadAsync(int movieId, CancellationToken ct)
    {
        var path = PathFor(movieId);
        try
        {
            if (!File.Exists(path) || DateTime.UtcNow - File.GetLastWriteTimeUtc(path) > MaxAge)
                return null;

            await using var stream = File.OpenRead(path);
            return await JsonSerializer.DeserializeAsync<MovieDetails>(stream, cancellationToken: ct);
        }
        catch (Exception ex) when (ex is IOException or JsonException)
        {
            return null; // a bad cache file just means "fetch it again"
        }
    }

    private static async Task TryWriteAsync(MovieDetails details, CancellationToken ct)
    {
        try
        {
            Directory.CreateDirectory(CacheDirectory);
            await using var stream = File.Create(PathFor(details.Id));
            await JsonSerializer.SerializeAsync(stream, details, cancellationToken: ct);
        }
        catch (IOException)
        {
            // The cache is best-effort; failing to write it must never break the app.
        }
    }
    public long GetSizeInBytes() =>
    Directory.Exists(CacheDirectory)
        ? new DirectoryInfo(CacheDirectory).EnumerateFiles().Sum(f => f.Length)
        : 0;

    public void Clear()
    {
        _memory.Clear();
        try
        {
            if (Directory.Exists(CacheDirectory))
                Directory.Delete(CacheDirectory, recursive: true);
        }
        catch (IOException)
        {
            // Best effort: a file in use will simply be rewritten later.
        }
    }

}
