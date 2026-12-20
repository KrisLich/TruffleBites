using TruffleBites.UI.Features.Movies;
using Wpf.Ui.Abstractions;
using Wpf.Ui.Controls;

namespace TruffleBites.UI;

public partial class MainWindow : FluentWindow
{
    public MainWindow(MainViewModel viewModel, INavigationViewPageProvider pageProvider)
    {
        DataContext = viewModel;
        InitializeComponent();

        RootNavigation.SetPageProviderService(pageProvider);
        Loaded += (_, _) => RootNavigation.Navigate(typeof(MoviesPage));
    }
}