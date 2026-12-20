using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using TruffleBites.UI.Shared;

namespace TruffleBites.UI.Features.Movies
{
    public partial class MoviesPage : Page
    {
        private readonly MoviesViewModel _viewModel;

        public MoviesPage(MoviesViewModel viewModel)
        {
            _viewModel = viewModel;
            DataContext = viewModel;
            InitializeComponent();
            Loaded += OnLoaded;
        }

        private void OnGridDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var source = e.OriginalSource as DependencyObject;

            // Double-clicking the rating dropdown must not open the details.
            if (VisualTree.FindAncestor<ComboBox>(source) is not null
            || VisualTree.FindAncestor<ButtonBase>(source) is not null)
            {
                return;
            }

            if (VisualTree.FindAncestor<DataGridRow>(source) is { DataContext: MovieRowViewModel row })
                _viewModel.OpenDetailsCommand.Execute(row);
        }

        private async void OnLoaded(object sender, RoutedEventArgs e) => 
            await _viewModel.EnsureFreshAsync();
    }
}
