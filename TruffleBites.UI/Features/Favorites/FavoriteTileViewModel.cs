using TruffleBites.Core.Domain;

namespace TruffleBites.UI.Features.Favorites;

public sealed class FavoriteTileViewModel(MovieSummary movie)
{
    public int Id => movie.Id;
    public string Title => movie.Title;
    public Uri? PosterUri => movie.PosterUri;
    public bool HasNoPoster => PosterUri is null;
    public bool IsFavorite => true; // every tile here is one; the heart icon reads this
    public string ToolTipText => movie.ReleaseYear is { } year ? $"{movie.Title} ({year})" : movie.Title;

    public MovieSummary ToSummary() => movie;
}