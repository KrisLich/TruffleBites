using TMDbLib.Client;
using TMDbLib.Objects.General;
using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Domain;

namespace TruffleBites.Infrastructure;

public sealed class TmdbFavoritesService(
    TMDbClient client, TmdbImages images, TmdbGenres genres) : IFavoritesService
{
    public async Task<IReadOnlyList<MovieSummary>> GetFavoritesAsync(CancellationToken ct = default)
    {
        var genresById = await genres.GetAsync(ct);
        await images.EnsureLoadedAsync(ct);

        var movies = new List<MovieSummary>();
        var page = 1;
        int totalPages;

        do
        {
            var response = await client.AccountGetFavoriteMoviesAsync(page, cancellationToken: ct);

            movies.AddRange(response.Results.Select(m => new MovieSummary(
                m.Id,
                m.Title,
                m.ReleaseDate?.Year,
                TmdbGenres.Resolve(m.GenreIds, genresById),
                m.VoteAverage,
                null,
                images.PosterUri(m.PosterPath))));

            totalPages = response.TotalPages;
            page++;
        } while (page <= totalPages);

        return movies;
    }

    public Task AddAsync(int movieId, CancellationToken ct = default) => SetAsync(movieId, true, ct);

    public Task RemoveAsync(int movieId, CancellationToken ct = default) => SetAsync(movieId, false, ct);

    private async Task SetAsync(int movieId, bool favorite, CancellationToken ct)
    {
        var accepted = await client.AccountChangeFavoriteStatusAsync(
            MediaType.Movie, movieId, favorite, cancellationToken: ct);

        if (!accepted)
            throw new InvalidOperationException("TMDB did not update your favorites.");
    }
}