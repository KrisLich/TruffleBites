namespace TruffleBites.Core.Domain;

public sealed record ExportedMovie(
    int Id,
    string Title,
    int? Year,
    double Rating,
    double? TmdbAverage,
    string? PosterPath,
    double? PreciseRating = null);

public sealed record RatingsExport(
    int FormatVersion,
    string App,
    DateTimeOffset ExportedAt,
    int AccountId,
    string AccountName,
    IReadOnlyList<ExportedMovie> Movies);