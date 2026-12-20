using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.DependencyInjection;
using TruffleBites.Core.Services;
using TruffleBites.UI.Features.About;
using TruffleBites.UI.Features.Actors;
using TruffleBites.UI.Features.AddMovie;
using TruffleBites.UI.Features.Compare;
using TruffleBites.UI.Features.Directors;
using TruffleBites.UI.Features.Favorites;
using TruffleBites.UI.Features.Login;
using TruffleBites.UI.Features.Movies;
using TruffleBites.UI.Features.Posters;
using TruffleBites.UI.Features.Ratings;
using TruffleBites.UI.Features.Settings;
using TruffleBites.UI.Features.Setup;
using TruffleBites.UI.Features.Tags;
using TruffleBites.UI.Features.Watchlist;
using TruffleBites.UI.Navigation;
using TruffleBites.UI.Services;
using TruffleBites.UI.Shared;
using Wpf.Ui.Abstractions;

namespace TruffleBites.UI;


internal static class DependencyInjection
{
    public static IServiceCollection AddPresentation(this IServiceCollection services)
    {
        services.AddSingleton<ShellCoordinator>();

        services.AddSingleton<MovieDetailsBackfill>();

        services.AddSingleton<IMessenger>(WeakReferenceMessenger.Default);

        services.AddSingleton<IDialogService, WpfUiDialogService>();

        services.AddScoped<IMovieDetailsPresenter, MovieDetailsPresenter>();

        services.AddSingleton<ApiKeyPrompt>();
        services.AddScoped<SettingsViewModel>();
        services.AddScoped<SettingsPage>();

        // Per login, so one account's tags can never show up under another.
        services.AddScoped<TagStore>();
        services.AddScoped<ITagPickerPresenter, TagPickerPresenter>();
        services.AddScoped<TagsViewModel>();
        services.AddScoped<TagsPage>();

        services.AddScoped<WatchlistViewModel>();
        services.AddScoped<WatchlistPage>();

        services.AddScoped<AboutViewModel>();
        services.AddScoped<AboutPage>();

        services.AddScoped<AddMovieViewModel>();
        services.AddScoped<AddMoviePage>();

        // Login phase: a fresh scope each time the login screen is shown.
        services.AddScoped<LoginViewModel>();
        services.AddScoped<LoginWindow>();

        // Signed-in phase: everything here lives and dies with one login.
        services.AddScoped<INavigationViewPageProvider, PageProvider>();
        services.AddScoped<MainViewModel>();
        services.AddScoped<MainWindow>();
        services.AddScoped<MoviesViewModel>();
        services.AddScoped<MoviesPage>();

        services.AddSingleton<IFileDialogs, WpfFileDialogs>();
        services.AddScoped<RatingsExporter>();
        services.AddScoped<CompareViewModel>();
        services.AddScoped<ComparePage>();

        // Per login, so one account's favorites can never show up under another.
        services.AddScoped<FavoritesStore>();
        services.AddScoped<FavoritesViewModel>();
        services.AddScoped<FavoritesPage>();

        // Per login, so one account's exact ratings can never show up under another.
        services.AddScoped<PreciseRatingBook>();
        services.AddScoped<RatingManager>();
        services.AddSingleton<IRatingPicker, RatingPicker>();

        services.AddSingleton<IPostersPresenter, PostersPresenter>();

        // Per login, so one account's ratings and pinned actors can never show up under another.
        services.AddScoped<RatingsCatalog>();
        services.AddScoped<ActorPins>();
        services.AddScoped<DirectorPins>();
        services.AddScoped<DirectorsViewModel>();
        services.AddScoped<DirectorsPage>();
        services.AddScoped<ActorsViewModel>();
        services.AddScoped<ActorsPage>();

        return services;
    }
}

