using System.Windows;

namespace TruffleBites.UI.Features.Ratings;

public sealed class RatingPicker : IRatingPicker
{
    public double? Pick(string movieTitle, double? current)
    {
        var viewModel = new RatingPickerViewModel(movieTitle, current);
        var window = new RatingPickerWindow(viewModel) { Owner = Application.Current.MainWindow };

        viewModel.Completed += window.Close;
        window.ShowDialog();

        return viewModel.Result;
    }
}