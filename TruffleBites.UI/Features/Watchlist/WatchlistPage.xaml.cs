using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using TruffleBites.UI.Shared;

namespace TruffleBites.UI.Features.Watchlist;

public partial class WatchlistPage : Page
{
    private readonly WatchlistViewModel _viewModel;

    public WatchlistPage(WatchlistViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnGridDoubleClick(object sender, MouseButtonEventArgs e)
    {
        var source = e.OriginalSource as DependencyObject;
        if (VisualTree.FindAncestor<ButtonBase>(source) is not null)
            return;

        if (VisualTree.FindAncestor<DataGridRow>(source)
            is { DataContext: WatchlistRowViewModel row })
        {
            _viewModel.OpenDetailsCommand.Execute(row);
        }
    }

    private async void OnLoaded(object sender, RoutedEventArgs e) =>
        await _viewModel.EnsureFreshAsync();
}
