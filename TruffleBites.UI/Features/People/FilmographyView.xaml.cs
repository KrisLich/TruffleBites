using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using TruffleBites.UI.Shared;

namespace TruffleBites.UI.Features.People;

public partial class FilmographyView : UserControl
{
    public FilmographyView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => ApplyConfig();
        Loaded += OnLoaded;
    }

    private FilmographyViewModel? ViewModel => DataContext as FilmographyViewModel;

    // A DataGrid column can't bind its own visibility, so it follows the configuration from here.
    private void ApplyConfig() =>
        RoleColumn.Visibility = ViewModel?.Config.ShowRoleColumn == false
            ? Visibility.Collapsed
            : Visibility.Visible;

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        ApplyConfig();

        if (ViewModel is { } viewModel)
            await viewModel.EnsureFreshAsync();
    }

    private void OnMoviesDoubleClick(object sender, MouseButtonEventArgs e)
    {
        var source = e.OriginalSource as DependencyObject;

        // Double-clicking the watchlist button must not open the details.
        if (VisualTree.FindAncestor<ButtonBase>(source) is not null)
            return;

        if (VisualTree.FindAncestor<DataGridRow>(source) is { DataContext: PersonMovieRowViewModel row })
            ViewModel?.OpenDetailsCommand.Execute(row);
    }
}