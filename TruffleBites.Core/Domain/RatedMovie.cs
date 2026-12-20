using TruffleBites.Core.Domain;

public sealed record RatedMovie(
    int Id,
    string Title,
    int? ReleaseYear,
    double UserRating,
    double CommunityRating,
    IReadOnlyList<string> Genres,
    Uri? PosterUri)
{
    public MovieSummary ToSummary() =>
        new(Id, Title, ReleaseYear, Genres, CommunityRating, UserRating, PosterUri);
}