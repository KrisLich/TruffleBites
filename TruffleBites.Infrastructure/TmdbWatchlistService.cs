using TMDbLib.Client;
using TMDbLib.Objects.General;
using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Domain;

namespace TruffleBites.Infrastructure;

public sealed class TmdbWatchlistService(
    TMDbClient client, TmdbImages images, TmdbGenres genres) : IWatchlistService
{
    public async Task<IReadOnlyList<WatchlistMovie>> GetWatchlistAsync(CancellationToken ct = default)
    {
        var genresById = await genres.GetAsync(ct);
        await images.EnsureLoadedAsync(ct);

        var movies = new List<WatchlistMovie>();
        var page = 1;
        int totalPages;

        do
        {
            var response = await client.AccountGetMovieWatchlistAsync(page, cancellationToken: ct);

            movies.AddRange(response.Results.Select(m => new WatchlistMovie(
                m.Id,
                m.Title,
                m.ReleaseDate?.Year,
                m.VoteAverage,
                TmdbGenres.Resolve(m.GenreIds, genresById),
                images.PosterUri(m.PosterPath))));

            totalPages = response.TotalPages;
            page++;
        } while (page <= totalPages);

        return movies;
    }

    public Task AddAsync(int movieId, CancellationToken ct = default) => SetAsync(movieId, true, ct);

    public Task RemoveAsync(int movieId, CancellationToken ct = default) => SetAsync(movieId, false, ct);

    private async Task SetAsync(int movieId, bool onWatchlist, CancellationToken ct)
    {
        var accepted = await client.AccountChangeWatchlistStatusAsync(MediaType.Movie, movieId, onWatchlist, cancellationToken: ct);

        if (!accepted)
            throw new InvalidOperationException("TMDB did not update the watchlist.");
    }
}