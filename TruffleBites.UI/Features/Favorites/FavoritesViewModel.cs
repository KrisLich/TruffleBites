using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TruffleBites.Core.Services;
using TruffleBites.UI.Features.Movies;
using TruffleBites.UI.Services;

namespace TruffleBites.UI.Features.Favorites;

public sealed partial class FavoritesViewModel : ObservableObject
{
    private readonly FavoritesStore _favorites;
    private readonly IMovieDetailsPresenter _presenter;
    private readonly IDialogService _dialogs;

    public FavoritesViewModel(
        FavoritesStore favorites,
        IMovieDetailsPresenter presenter,
        IDialogService dialogs)
    {
        _favorites = favorites;
        _presenter = presenter;
        _dialogs = dialogs;

        _favorites.Changed += Rebuild;
        Rebuild();
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoTiles))]
    private IReadOnlyList<FavoriteTileViewModel> _tiles = [];

    [ObservableProperty]
    private string _countText = "";

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private string? _statusMessage;

    public bool HasNoTiles => Tiles.Count == 0 && !IsLoading;

    partial void OnIsLoadingChanged(bool value) => OnPropertyChanged(nameof(HasNoTiles));

    public async Task EnsureLoadedAsync()
    {
        IsLoading = true;
        ErrorMessage = null;
        try
        {
            await _favorites.EnsureLoadedAsync();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not load your favorites: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        IsLoading = true;
        ErrorMessage = null;
        StatusMessage = null;
        try
        {
            await _favorites.RefreshAsync();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not load your favorites: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void OpenDetails(FavoriteTileViewModel? tile)
    {
        if (tile is not null)
            _presenter.Show(tile.ToSummary());
    }

    [RelayCommand]
    private async Task RemoveAsync(FavoriteTileViewModel? tile)
    {
        if (tile is null)
            return;

        var confirmed = await _dialogs.ConfirmAsync(
            "Remove favorite",
            $"Remove \"{tile.Title}\" from your favorites?",
            "Remove");

        if (!confirmed)
            return;

        try
        {
            await _favorites.RemoveAsync(tile.Id);
            ErrorMessage = null;
            StatusMessage = $"Removed {tile.Title} from your favorites";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not remove {tile.Title}: {ex.Message}";
        }
    }

    private void Rebuild()
    {
        Tiles = _favorites.Favorites.Select(m => new FavoriteTileViewModel(m)).ToList();
        CountText = Tiles.Count == 1 ? "1 movie" : $"{Tiles.Count} movies";
        OnPropertyChanged(nameof(HasNoTiles));
    }
}