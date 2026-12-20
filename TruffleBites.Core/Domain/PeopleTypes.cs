namespace TruffleBites.Core.Domain;

public enum PersonRole { Actor, Director }

public sealed record PersonSummary(int Id, string Name, string? ProfilePath, string? KnownFor = null);

public sealed record PersonCredit(
    int MovieId,
    string Title,
    DateOnly? ReleaseDate,
    string? Character,
    string? PosterPath,
    bool IsSelf,
    double VoteAverage = 0,
    int VoteCount = 0,
    double Popularity = 0);

public sealed record PersonProfile(PersonSummary Person, IReadOnlyList<PersonCredit> Credits);

public enum MovieStatus { NotSeen, OnWatchlist, Seen }

public sealed record FilmographyStats(int Total, int Seen, int OnWatchlist, double? AverageRating)
{
    public double Percent => Total == 0 ? 0 : 100.0 * Seen / Total;
}