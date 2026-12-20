using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using TruffleBites.UI.Shared;

namespace TruffleBites.UI.Features.Favorites;

public partial class FavoritesPage : Page
{
    private readonly FavoritesViewModel _viewModel;

    public FavoritesPage(FavoritesViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e) =>
        await _viewModel.EnsureLoadedAsync();

    private void OnPosterMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2 && sender is FrameworkElement { DataContext: FavoriteTileViewModel tile })
        {
            e.Handled = true;
            _viewModel.OpenDetailsCommand.Execute(tile);
        }
    }

    private void OnPreviewMouseWheel(object sender, MouseWheelEventArgs e) =>
        ScrollWheel.Forward(sender, e);
}