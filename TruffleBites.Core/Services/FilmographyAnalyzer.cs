using System.Text.RegularExpressions;
using TruffleBites.Core.Domain;

namespace TruffleBites.Core.Services;

public static partial class FilmographyAnalyzer
{
    [GeneratedRegex(@"^(self|himself|herself|themselves|themself)\b", RegexOptions.IgnoreCase)]
    private static partial Regex SelfPattern();

    /// <summary>Documentaries and specials credit the actor as "Self", "Himself", "archive footage", and so on.</summary>
    public static bool LooksLikeSelf(string? character)
    {
        if (string.IsNullOrWhiteSpace(character))
            return false;

        var text = character.Trim();
        return SelfPattern().IsMatch(text)
               || text.Contains("archive footage", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsReleased(PersonCredit credit, DateOnly today) =>
        credit.ReleaseDate is { } date && date <= today;

    /// <summary>TMDB lists a movie once per role, so an actor with two roles appears twice.</summary>
    public static IReadOnlyList<PersonCredit> MergeDuplicates(IEnumerable<PersonCredit> credits) =>
        credits
            .GroupBy(c => c.MovieId)
            .Select(group =>
            {
                var characters = group
                    .Select(c => c.Character)
                    .Where(c => !string.IsNullOrWhiteSpace(c))
                    .Distinct()
                    .ToList();

                return group.First() with
                {
                    Character = characters.Count == 0 ? null : string.Join(" / ", characters),
                    IsSelf = group.All(c => c.IsSelf)
                };
            })
            .ToList();

    public static FilmographyStats Compute(
        IEnumerable<PersonCredit> credits, Func<int, double?> ratingOf, Func<int, bool> isOnWatchlist)
    {
        var list = credits.ToList();

        var ratings = list
            .Select(c => ratingOf(c.MovieId))
            .Where(r => r is not null)
            .Select(r => r!.Value)
            .ToList();

        var onWatchlist = list.Count(c => ratingOf(c.MovieId) is null && isOnWatchlist(c.MovieId));

        return new FilmographyStats(
            list.Count,
            ratings.Count,
            onWatchlist,
            ratings.Count > 0 ? ratings.Average() : null);
    }
}