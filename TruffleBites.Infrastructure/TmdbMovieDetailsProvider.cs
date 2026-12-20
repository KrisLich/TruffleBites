using System;
using System.Collections.Generic;
using System.Text;
using TMDbLib.Client;
using TMDbLib.Objects.Movies;
using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Domain;

namespace TruffleBites.Infrastructure;

public sealed class TmdbMovieDetailsProvider(TMDbClient client, TmdbImages images) : IMovieDetailsProvider
{
    private const int MaxCast = 10;

    public async Task<MovieDetails> GetDetailsAsync(int movieId, CancellationToken ct = default)
    {
        await images.EnsureLoadedAsync(ct);

        // One request returns the movie and its credits.
        var movie = await client.GetMovieAsync(movieId, MovieMethods.Credits, cancellationToken: ct);

        var director = string.Join(", ",
            movie.Credits.Crew.Where(c => c.Job == "Director").Select(c => c.Name).Distinct());

        var cast = movie.Credits.Cast
            .OrderBy(c => c.Order)
            .Take(MaxCast)
            .Select(c => new CastMember(c.Name, c.Character, images.ProfileUri(c.ProfilePath)))
            .ToList();

        return new MovieDetails(
    movie.Id,
    movie.Runtime is > 0 ? movie.Runtime : null, // TMDB uses 0 for "unknown"
    director.Length > 0 ? director : null,
    movie.Overview,
    images.LargePosterUri(movie.PosterPath),
    cast,
    string.IsNullOrWhiteSpace(movie.Tagline) ? null : movie.Tagline.Trim());
    }
}
