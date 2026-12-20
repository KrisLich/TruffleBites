using TMDbLib.Client;
using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Domain;

namespace TruffleBites.Infrastructure;

public sealed class TmdbRatedMoviesProvider(
    TMDbClient client, TmdbImages images, TmdbGenres genres) : IRatedMoviesProvider
{
    public async Task<IReadOnlyList<RatedMovie>> GetRatedMoviesAsync(CancellationToken ct = default)
    {
        var genresById = await genres.GetAsync(ct);
        await images.EnsureLoadedAsync(ct);

        var movies = new List<RatedMovie>();
        var page = 1;
        int totalPages;

        do
        {
            var response = await client.AccountGetRatedMoviesAsync(page, cancellationToken: ct);

            movies.AddRange(response.Results.Select(m => new RatedMovie(
                m.Id,
                m.Title,
                m.ReleaseDate?.Year,
                m.Rating,
                m.VoteAverage,
                TmdbGenres.Resolve(m.GenreIds, genresById),
                images.PosterUri(m.PosterPath))));

            totalPages = response.TotalPages;
            page++;
        } while (page <= totalPages);

        return movies;
    }
}