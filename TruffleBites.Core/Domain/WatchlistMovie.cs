using TruffleBites.Core.Domain;

public sealed record WatchlistMovie(
    int Id,
    string Title,
    int? ReleaseYear,
    double CommunityRating,
    IReadOnlyList<string> Genres,
    Uri? PosterUri)
{
    public MovieSummary ToSummary() =>
        new(Id, Title, ReleaseYear, Genres, CommunityRating, null, PosterUri);
}