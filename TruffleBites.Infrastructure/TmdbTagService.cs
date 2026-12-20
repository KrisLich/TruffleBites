using TMDbLib.Client;
using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Domain;
using TMDbLib.Objects.Search;

namespace TruffleBites.Infrastructure;

public sealed class TmdbTagService(TMDbClient client, TmdbImages images, TmdbGenres genres) : ITagService
{
    private const int MaxPagesPerList = 100; // a safety stop, not a real limit

    public async Task<IReadOnlyList<TagContents>> LoadAllAsync(CancellationToken ct = default)
    {
        var genresById = await genres.GetAsync(ct);
        await images.EnsureLoadedAsync(ct);

        var tags = new List<Tag>();
        var page = 1;
        int totalPages;
        do
        {
            var response = await client.AccountGetListsAsync(page, cancellationToken: ct);
            tags.AddRange(response.Results.Select(l => new Tag(l.Id, l.Name, l.Description)));
            totalPages = response.TotalPages;
            page++;
        } while (page <= totalPages);

        using var gate = new SemaphoreSlim(4); // four lists at a time
        var loading = tags.Select(async tag =>
        {
            await gate.WaitAsync(ct);
            try
            {
                var movies = await LoadMoviesAsync(tag.Id, genresById, ct);
                return (TagContents?)new TagContents(tag, movies);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // A list we can't read (for example one that isn't a movie list) is skipped
                // so it doesn't stop all the others from loading.
                return null;
            }
            finally
            {
                gate.Release();
            }
        });

        var results = await Task.WhenAll(loading);
        return results.OfType<TagContents>().ToList();
    }

    private async Task<List<MovieSummary>> LoadMoviesAsync(
    int listId, IReadOnlyDictionary<int, string> genresById, CancellationToken ct)
    {
        var seen = new HashSet<(string MediaType, int Id)>();
        var movies = new List<MovieSummary>();

        for (var page = 1; page <= MaxPagesPerList; page++)
        {
            var details = await client.GetListAsync(listId, page: page, cancellationToken: ct);
            var items = details?.Items?.ToList();

            if (items is null || items.Count == 0)
                break;

            var newOnPage = 0;
            foreach (var item in items)
            {
                // Movies and TV shows can share an id, so the media type is part of the key.
                if (!seen.Add((item.MediaType.ToString(), item.Id)))
                    continue;

                newOnPage++;

                // The list can contain TV shows too; only movies become tag entries.
                if (item is SearchMovie m)
                {
                    movies.Add(new MovieSummary(
                        m.Id,
                        m.Title,
                        m.ReleaseDate?.Year,
                        TmdbGenres.Resolve(m.GenreIds, genresById),
                        m.VoteAverage,
                        null,
                        images.PosterUri(m.PosterPath)));
                }
            }

            // If a page brought nothing new, the server ignored the page number: stop, don't loop forever.
            if (newOnPage == 0)
                break;
        }

        return movies;
    }

    public async Task<Tag> CreateAsync(string name, string? description, CancellationToken ct = default)
    {
        var id = await client.ListCreateAsync(name, description ?? "", cancellationToken: ct);
        if (id <= 0)
            throw new InvalidOperationException("TMDB did not create the list.");

        return new Tag(id, name, description);
    }

    public async Task DeleteAsync(int tagId, CancellationToken ct = default)
    {
        if (!await client.ListDeleteAsync(tagId, ct))
            throw new InvalidOperationException("TMDB did not delete the list.");
    }

    public async Task AddMovieAsync(int tagId, int movieId, CancellationToken ct = default)
    {
        if (!await client.ListAddMovieAsync(tagId, movieId, ct))
            throw new InvalidOperationException(
                "TMDB did not add the movie to the list (it may already be in it; try Refresh).");
    }

    public async Task RemoveMovieAsync(int tagId, int movieId, CancellationToken ct = default)
    {
        if (!await client.ListRemoveMovieAsync(tagId, movieId, ct))
            throw new InvalidOperationException(
                "TMDB did not remove the movie from the list (it may no longer be in it; try Refresh).");
    }
}