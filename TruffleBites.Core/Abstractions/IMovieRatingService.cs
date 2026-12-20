using System;
using System.Collections.Generic;
using System.Text;

namespace TruffleBites.Core.Abstractions;

public interface IMovieRatingService
{
    /// <summary>Rates a movie, or changes the rating if it was already rated.</summary>
    Task RateAsync(int movieId, double rating, CancellationToken ct = default);

    /// <summary>Removes your rating, which also takes the movie off your list.</summary>
    Task RemoveRatingAsync(int movieId, CancellationToken ct = default);
}