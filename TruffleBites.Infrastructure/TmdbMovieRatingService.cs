using System;
using System.Collections.Generic;
using System.Text;
using TMDbLib.Client;
using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Domain;

namespace TruffleBites.Infrastructure;

public sealed class TmdbMovieRatingService(TMDbClient client) : IMovieRatingService
{
    public async Task RateAsync(int movieId, double rating, CancellationToken ct = default)
    {
        if (!RatingScale.IsValid(rating))
            throw new ArgumentOutOfRangeException(nameof(rating),
                $"Rating must be between {RatingScale.Min} and {RatingScale.Max} in steps of {RatingScale.Step}.");

        var accepted = await client.MovieSetRatingAsync(movieId, rating, cancellationToken: ct);
        if (!accepted)
            throw new InvalidOperationException("TMDB did not accept the rating.");
    }

    public async Task RemoveRatingAsync(int movieId, CancellationToken ct = default)
    {
        var removed = await client.MovieRemoveRatingAsync(movieId, cancellationToken: ct);
        if (!removed)
            throw new InvalidOperationException("TMDB did not remove the rating.");
    }
}
