using System.Windows;
using TruffleBites.Core.Domain;
using TruffleBites.Core.Services;

namespace TruffleBites.UI.Features.Tags;

public sealed class TagPickerPresenter(TagStore store) : ITagPickerPresenter
{
    public void Show(MovieSummary movie)
    {
        var viewModel = new TagPickerViewModel(movie, store);
        var window = new TagPickerWindow(viewModel) { Owner = Application.Current.MainWindow };

        viewModel.Completed += window.Close;
        window.ShowDialog();
    }
}