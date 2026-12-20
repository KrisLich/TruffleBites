using CommunityToolkit.Mvvm.Messaging;
using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Domain;
using TruffleBites.Core.Services;
using TruffleBites.UI.Features.Movies;
using TruffleBites.UI.Features.People;

namespace TruffleBites.UI.Features.Directors;

public sealed class DirectorsViewModel(
    IPeopleService people,
    DirectorPins pins,
    RatingsCatalog catalog,
    IWatchlistService watchlist,
    IImageUrls images,
    IMovieDetailsPresenter presenter,
    IMessenger messenger)
    : FilmographyViewModel(DirectorConfig, people, pins, catalog, watchlist, images, presenter, messenger)
{
    private static readonly FilmographyConfig DirectorConfig = new(
        PersonRole.Director,
        Heading: "Directors",
        Subtitle: "See how much of a director's work you have watched",
        SearchPlaceholder: "Search for a director...",
        EmptyHint: "Search for a director, or open one you have pinned.",
        ShowSelfOption: false,
        ShowRoleColumn: false);
}