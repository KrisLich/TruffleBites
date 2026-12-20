using TMDbLib.Client;
using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Domain;

namespace TruffleBites.Infrastructure;

public sealed class TmdbPosterProvider(TMDbClient client, TmdbImages images) : IPosterProvider
{
    // TMDB only returns posters in the languages you ask for ("null" means a poster without text).
    // There is no "all", so this is a broad list of common ones.
    private const string Languages =
        "en,null,fr,de,es,it,pt,ja,ko,zh,ru,pl,nl,sv,da,no,fi,cs,hu,tr,el,he,ar,hi,th,id,uk,ro,bg,hr,sr,sk,sl,lt,lv,et,fa,vi,ca,ms";

    public async Task<IReadOnlyList<PosterImage>> GetPostersAsync(int movieId, CancellationToken ct = default)
    {
        await images.EnsureLoadedAsync(ct);

        var response = await client.GetMovieImagesAsync(
            movieId, language: null, includeImageLanguage: Languages, cancellationToken: ct);

        if (response?.Posters is not { } posters)
            return [];

        return posters
            .Where(p => !string.IsNullOrEmpty(p.FilePath))
            .OrderByDescending(p => p.VoteAverage)
            .ThenByDescending(p => p.Width)
            .Select(p => new PosterImage(
                images.PosterThumbnailUrl(p.FilePath),
                images.OriginalUrl(p.FilePath),
                p.Iso_639_1,
                p.Width,
                p.Height,
                p.VoteAverage))
            .ToList();
    }
}