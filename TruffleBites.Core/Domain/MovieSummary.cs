namespace TruffleBites.Core.Domain;

/// <summary>What the details window needs to know about a movie from whichever list it came from.</summary>
public sealed record MovieSummary(
    int Id,
    string Title,
    int? ReleaseYear,
    IReadOnlyList<string> Genres,
    double CommunityRating,
    double? UserRating,
    Uri? PosterUri);