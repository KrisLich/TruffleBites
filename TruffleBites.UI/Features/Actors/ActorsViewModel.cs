using CommunityToolkit.Mvvm.Messaging;
using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Domain;
using TruffleBites.Core.Services;
using TruffleBites.UI.Features.Movies;
using TruffleBites.UI.Features.People;

namespace TruffleBites.UI.Features.Actors;

public sealed class ActorsViewModel(
    IPeopleService people,
    ActorPins pins,
    RatingsCatalog catalog,
    IWatchlistService watchlist,
    IImageUrls images,
    IMovieDetailsPresenter presenter,
    IMessenger messenger)
    : FilmographyViewModel(ActorConfig, people, pins, catalog, watchlist, images, presenter, messenger)
{
    private static readonly FilmographyConfig ActorConfig = new(
        PersonRole.Actor,
        Heading: "Actors",
        Subtitle: "See how much of an actor's work you have watched",
        SearchPlaceholder: "Search for an actor...",
        EmptyHint: "Search for an actor, or open one you have pinned.",
        ShowSelfOption: true,
        ShowRoleColumn: true);
}