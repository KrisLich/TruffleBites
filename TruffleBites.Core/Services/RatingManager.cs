using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Domain;

namespace TruffleBites.Core.Services;

public sealed record RatingOutcome(double Value, double TmdbValue, bool PreciseStored)
{
    /// <summary>A short description for status messages.</summary>
    public string Summary =>
        RatingScale.IsValid(Value) ? $"{Value:0.0}"
        : PreciseStored ? $"{Value:0.0} (TMDB stores {TmdbValue:0.0})"
        : $"{TmdbValue:0.0} on TMDB; the exact {Value:0.0} could not be saved on this PC";
}

/// <summary>Every rating change goes through here, so TMDB and the exact-rating file stay together.</summary>
public sealed class RatingManager(IMovieRatingService ratings, PreciseRatingBook book)
{
    public async Task<RatingOutcome> RateAsync(int movieId, double rating, CancellationToken ct = default)
    {
        var precise = RatingScale.RoundToPrecise(rating);
        if (!RatingScale.IsValidPrecise(precise))
            throw new ArgumentOutOfRangeException(nameof(rating),
                $"A rating must be between {RatingScale.PreciseMin} and {RatingScale.Max}.");

        var tmdbValue = RatingScale.ToTmdb(precise);

        // TMDB first: if it refuses, nothing is remembered locally.
        await ratings.RateAsync(movieId, tmdbValue, ct);

        var stored = await book.SetAsync(movieId, precise, ct);
        return new RatingOutcome(precise, tmdbValue, stored);
    }

    public async Task RemoveAsync(int movieId, CancellationToken ct = default)
    {
        await ratings.RemoveRatingAsync(movieId, ct);
        await book.ClearAsync(movieId, ct);
    }
}