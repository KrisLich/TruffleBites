using TMDbLib.Client;
using TMDbLib.Objects.Search;
using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Domain;

namespace TruffleBites.Infrastructure;

public sealed class TmdbMovieSearchProvider(TMDbClient client, TmdbImages images, TmdbGenres genres)
    : IMovieSearchProvider
{
    public async Task<IReadOnlyList<MovieSearchResult>> SearchAsync(string query, CancellationToken ct = default)
    {
        var genresById = await genres.GetAsync(ct);
        await images.EnsureLoadedAsync(ct);

        var response = await client.SearchMovieAsync(query, cancellationToken: ct);

        using var gate = new SemaphoreSlim(5);
        var tasks = response.Results.Select(async movie =>
        {
            await gate.WaitAsync(ct);
            try
            {
                return await ToResultAsync(movie, genresById, ct);
            }
            finally
            {
                gate.Release();
            }
        });

        return await Task.WhenAll(tasks);
    }

    private async Task<MovieSearchResult> ToResultAsync(
        SearchMovie movie, IReadOnlyDictionary<int, string> genresById, CancellationToken ct)
    {
        double? userRating = null;
        var onWatchlist = false;
        try
        {
            var state = await client.GetMovieAccountStateAsync(movie.Id, cancellationToken: ct);
            userRating = state.Rating;
            onWatchlist = state.Watchlist;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Not being able to tell shouldn't fail the whole search.
        }

        return new MovieSearchResult(
            movie.Id, movie.Title, movie.ReleaseDate?.Year, movie.Overview,
            images.PosterUri(movie.PosterPath), userRating, onWatchlist,
            TmdbGenres.Resolve(movie.GenreIds, genresById), movie.VoteAverage);
    }
}