namespace TruffleBites.Core.Domain;

public enum ComparisonKind { Both, OnlyTheirs, OnlyMine }

public sealed record ComparisonEntry(
    int MovieId,
    string Title,
    int? Year,
    Uri? PosterUri,
    string? PosterPath,
    double? TheirRating,
    double? MyRating,
    double? CommunityRating)
{
    public ComparisonKind Kind =>
        TheirRating is not null && MyRating is not null ? ComparisonKind.Both
        : TheirRating is not null ? ComparisonKind.OnlyTheirs
        : ComparisonKind.OnlyMine;

    /// <summary>My rating minus theirs: positive means I rated it higher.</summary>
    public double? Difference =>
    TheirRating is { } theirs && MyRating is { } mine ? Math.Round(mine - theirs, 1) : null;
}

public sealed record ComparisonSummary(
    int InCommon,
    int SameScore,
    int IRatedHigher,
    int TheyRatedHigher,
    int OnlyTheirs,
    int OnlyMine,
    double? MeanAbsoluteDifference,
    double? MeanDifference);