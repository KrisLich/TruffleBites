using Microsoft.Extensions.DependencyInjection;
using TMDbLib.Client;
using TruffleBites.Core.Abstractions;

namespace TruffleBites.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string apiKey)
    {
        services.AddSingleton(new ActiveApiKey(apiKey));

        // One client for the whole app: it holds the logged-in session.
        services.AddSingleton(_ => new TMDbClient(apiKey));

        services.AddSingleton<TmdbImages>();
        services.AddSingleton<IImageUrls>(sp => sp.GetRequiredService<TmdbImages>());
        services.AddSingleton<TmdbGenres>();

        services.AddSingleton<IAuthenticationService, TmdbAuthenticationService>();
        services.AddSingleton<ISessionStore, DpapiSessionStore>();
        services.AddSingleton<IUrlLauncher, ShellUrlLauncher>();

        services.AddSingleton<IRatedMoviesProvider, TmdbRatedMoviesProvider>();
        services.AddSingleton<IMovieSearchProvider, TmdbMovieSearchProvider>();
        services.AddSingleton<IMovieRatingService, TmdbMovieRatingService>();
        services.AddSingleton<IWatchlistService, TmdbWatchlistService>();
        services.AddSingleton<IFavoritesService, TmdbFavoritesService>();
        services.AddSingleton<ITagService, TmdbTagService>();
        services.AddSingleton<IPeopleService, TmdbPeopleService>();
        services.AddSingleton<IPosterProvider, TmdbPosterProvider>();

        services.AddSingleton<TmdbMovieDetailsProvider>();
        services.AddSingleton(sp => new CachedMovieDetailsProvider(sp.GetRequiredService<TmdbMovieDetailsProvider>()));
        services.AddSingleton<IMovieDetailsProvider>(sp => sp.GetRequiredService<CachedMovieDetailsProvider>());
        services.AddSingleton<IMovieDetailsCache>(sp => sp.GetRequiredService<CachedMovieDetailsProvider>());

        services.AddSingleton<IImportedListStore, JsonImportedListStore>();
        services.AddSingleton<ITagColorStore, JsonTagColorStore>();
        services.AddSingleton<IPreciseRatingStore, JsonPreciseRatingStore>();
        services.AddSingleton<IPinnedPeopleStore, JsonPinnedPeopleStore>();

        return services;
    }
}