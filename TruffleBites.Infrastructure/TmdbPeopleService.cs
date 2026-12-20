using TMDbLib.Client;
using TMDbLib.Objects.People;
using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Domain;
using TruffleBites.Core.Services;

namespace TruffleBites.Infrastructure;

public sealed class TmdbPeopleService(TMDbClient client, TmdbImages images) : IPeopleService
{
    public async Task<IReadOnlyList<PersonSummary>> SearchAsync(
        string query, PersonRole role, CancellationToken ct = default)
    {
        await images.EnsureLoadedAsync(ct);

        var response = await client.SearchPersonAsync(query, cancellationToken: ct);
        var preferred = role == PersonRole.Director ? "Directing" : "Acting";

        return response.Results
            .Select(p => new PersonSummary(p.Id, p.Name, p.ProfilePath, p.KnownForDepartment))
            .OrderBy(p => string.Equals(p.KnownFor, preferred, StringComparison.OrdinalIgnoreCase) ? 0 : 1)
            .ToList();
    }

    public async Task<PersonProfile> GetFilmographyAsync(
        int personId, PersonRole role, CancellationToken ct = default)
    {
        await images.EnsureLoadedAsync(ct);

        var person = await client.GetPersonAsync(personId, PersonMethods.MovieCredits, cancellationToken: ct)
                     ?? throw new InvalidOperationException("TMDB could not find that person.");

        var summary = new PersonSummary(person.Id, person.Name, person.ProfilePath);

        var movieCredits = person.MovieCredits;
        if (movieCredits is null)
            return new PersonProfile(summary, []);

        IEnumerable<PersonCredit> credits = role == PersonRole.Director
    ? movieCredits.Crew
        .Where(c => c.Job == "Director" && !string.IsNullOrWhiteSpace(c.Title))
        .Select(c => new PersonCredit(
            c.Id, c.Title, ToDate(c.ReleaseDate), null, c.PosterPath, false,
            c.VoteAverage, c.VoteCount, c.Popularity))
    : movieCredits.Cast
        .Where(c => !string.IsNullOrWhiteSpace(c.Title))
        .Select(c => new PersonCredit(
            c.Id, c.Title, ToDate(c.ReleaseDate), c.Character, c.PosterPath,
            FilmographyAnalyzer.LooksLikeSelf(c.Character),
            c.VoteAverage, c.VoteCount, c.Popularity));

        return new PersonProfile(summary, FilmographyAnalyzer.MergeDuplicates(credits));
    }

    // Whichever date type TMDbLib uses for release dates, one of these two fits.
    private static DateOnly? ToDate(DateTime? date) => date is { } d ? DateOnly.FromDateTime(d) : null;
    private static DateOnly? ToDate(DateOnly? date) => date;
}