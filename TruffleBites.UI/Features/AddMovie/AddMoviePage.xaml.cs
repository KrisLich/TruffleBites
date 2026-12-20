using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using TruffleBites.UI.Shared;

namespace TruffleBites.UI.Features.AddMovie;

public partial class AddMoviePage : Page
{
    public AddMoviePage(AddMovieViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();
    }

    private void OnResultsPreviewMouseWheel(object sender, MouseWheelEventArgs e) =>
        ScrollWheel.Forward(sender, e);

    private void OnCardMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount != 2)
            return;

        // Double-clicking one of the buttons (rate, watchlist, heart) must not open the details.
        if (VisualTree.FindAncestor<ButtonBase>(e.OriginalSource as DependencyObject) is not null)
            return;

        if (sender is FrameworkElement { DataContext: SearchResultViewModel result })
        {
            e.Handled = true;
            result.ShowDetailsCommand.Execute(null);
        }
    }
}