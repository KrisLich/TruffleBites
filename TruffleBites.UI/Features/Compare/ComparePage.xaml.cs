using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.ComponentModel;
using TruffleBites.UI.Shared;
using System.Windows.Controls.Primitives;

namespace TruffleBites.UI.Features.Compare;

public partial class ComparePage : Page
{
    private readonly CompareViewModel _viewModel;

    public ComparePage(CompareViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();

        // A DataGrid column can't bind its own header, so it follows the view model from here.
        viewModel.PropertyChanged += OnViewModelPropertyChanged;
        Loaded += OnLoaded;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CompareViewModel.TheirColumnHeader))
            TheirColumn.Header = _viewModel.TheirColumnHeader;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e) =>
        await _viewModel.EnsureLoadedAsync();

    private void OnRowsDoubleClick(object sender, MouseButtonEventArgs e)
    {
        var source = e.OriginalSource as DependencyObject;

        if (VisualTree.FindAncestor<ComboBox>(source) is not null
            || VisualTree.FindAncestor<ButtonBase>(source) is not null)
        {
            return;
        }

        if (VisualTree.FindAncestor<DataGridRow>(source) is { DataContext: ComparisonRowViewModel row })
            _viewModel.OpenDetailsCommand.Execute(row);
    }

    private void OnDragOver(object sender, DragEventArgs e)
    {
        var hasFiles = e.Data.GetDataPresent(DataFormats.FileDrop);

        e.Effects = hasFiles ? DragDropEffects.Copy : DragDropEffects.None;
        DropOverlay.Visibility = hasFiles ? Visibility.Visible : Visibility.Collapsed;
        e.Handled = true;
    }

    private void OnDragLeave(object sender, DragEventArgs e) =>
        DropOverlay.Visibility = Visibility.Collapsed;

    private async void OnDrop(object sender, DragEventArgs e)
    {
        DropOverlay.Visibility = Visibility.Collapsed;
        e.Handled = true;

        if (e.Data.GetData(DataFormats.FileDrop) is not string[] { Length: > 0 } files)
            return;

        // Let the drop finish first: a dialog opened inside the handler would freeze Explorer.
        await Task.Yield();

        foreach (var file in files)
            await _viewModel.ImportFileAsync(file);
    }
}
