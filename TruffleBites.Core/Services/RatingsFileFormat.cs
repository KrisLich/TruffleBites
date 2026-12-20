using System.Text.Json;
using System.Text.RegularExpressions;
using TruffleBites.Core.Domain;

namespace TruffleBites.Core.Services;

public static partial class RatingsFileFormat
{
    public const int CurrentVersion = 1;
    public const string AppName = "TruffleBites";
    public const long MaxFileBytes = 10 * 1024 * 1024;

    private const int MaxMovies = 50_000;
    private const string NotOurFile = "This file isn't a TruffleBites ratings export.";

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    [GeneratedRegex(@"^/[A-Za-z0-9_-]{1,100}\.(jpg|jpeg|png|webp)$")]
    private static partial Regex PosterPathPattern();

    public static RatingsExport CreateExport(UserAccount account, IEnumerable<MovieSummary> movies, DateTimeOffset now)
    {
        var items = movies
            .Where(m => m.UserRating is not null)
            .OrderBy(m => m.Title, StringComparer.CurrentCultureIgnoreCase)
            .Select(m =>
            {
                var mine = m.UserRating!.Value;
                var onTmdb = RatingScale.IsValid(mine);

                return new ExportedMovie(
                    m.Id,
                    m.Title,
                    m.ReleaseYear,
                    onTmdb ? mine : RatingScale.ToTmdb(mine),                  // always a value TMDB accepts
                    m.CommunityRating > 0 ? m.CommunityRating : (double?)null,
                    PosterPathOf(m.PosterUri),
                    onTmdb ? null : RatingScale.RoundToPrecise(mine));         // only when it adds something
            })
            .ToList();

        return new RatingsExport(CurrentVersion, AppName, now, account.Id, account.DisplayName, items);
    }

    public static string Serialize(RatingsExport export) => JsonSerializer.Serialize(export, Options);

    /// <summary>Reads and validates a file's text. The file is untrusted, so anything odd is rejected.</summary>
    public static RatingsExport Parse(string json)
    {
        if (string.IsNullOrWhiteSpace(json) || json.Length > MaxFileBytes)
            throw new RatingsFileException(NotOurFile);

        RatingsExport? export;
        try
        {
            export = JsonSerializer.Deserialize<RatingsExport>(json, Options);
        }
        catch (JsonException)
        {
            throw new RatingsFileException(NotOurFile);
        }

        if (export is null || export.App != AppName)
            throw new RatingsFileException(NotOurFile);

        if (export.FormatVersion > CurrentVersion)
            throw new RatingsFileException(
                "This file was made by a newer version of TruffleBites. Update the app to open it.");

        if (export.FormatVersion < 1 || export.AccountId <= 0
            || export.Movies is null || export.Movies.Count > MaxMovies)
            throw new RatingsFileException("This ratings file is damaged or incomplete.");

        var movies = new List<ExportedMovie>();
        foreach (var movie in export.Movies.Where(m => m is not null).DistinctBy(m => m.Id))
        {
            if (!IsValid(movie))
                throw new RatingsFileException(
                    $"This ratings file contains an invalid entry (movie id {movie.Id}).");

            movies.Add(movie);
        }

        return export with { AccountName = CleanName(export.AccountName), Movies = movies };
    }

    /// <summary>"https://image.tmdb.org/t/p/w154/abc.jpg" becomes "/abc.jpg".</summary>
    public static string? PosterPathOf(Uri? uri)
    {
        var last = uri?.Segments.LastOrDefault()?.Trim('/');
        return string.IsNullOrEmpty(last) ? null : "/" + last;
    }

    private static bool IsValid(ExportedMovie m) =>
    m.Id > 0
    && !string.IsNullOrWhiteSpace(m.Title) && m.Title.Length <= 300
    && RatingScale.IsValid(m.Rating)
    && (m.PreciseRating is null
        || (RatingScale.IsValidPrecise(m.PreciseRating.Value)
            && RatingScale.ToTmdb(m.PreciseRating.Value) == m.Rating))
    && (m.Year is null or >= 1850 and <= 2200)
    && (m.TmdbAverage is null or >= 0 and <= 10)
    && (m.PosterPath is null || PosterPathPattern().IsMatch(m.PosterPath));

    private static string CleanName(string? name)
    {
        var cleaned = new string((name ?? "").Where(c => !char.IsControl(c)).ToArray()).Trim();
        if (cleaned.Length > 60)
            cleaned = cleaned[..60];

        return cleaned.Length == 0 ? "Unknown" : cleaned;
    }
}