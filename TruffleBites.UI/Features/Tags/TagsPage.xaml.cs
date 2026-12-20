using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using TruffleBites.UI.Shared;

namespace TruffleBites.UI.Features.Tags;

public partial class TagsPage : Page
{
    private readonly TagsViewModel _viewModel;

    public TagsPage(TagsViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e) =>
        await _viewModel.EnsureLoadedAsync();

    private void OnMoviesDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (VisualTree.FindAncestor<DataGridRow>(e.OriginalSource as DependencyObject)
            is { DataContext: TagMovieRowViewModel row })
        {
            _viewModel.OpenDetailsCommand.Execute(row);
        }
    }
}