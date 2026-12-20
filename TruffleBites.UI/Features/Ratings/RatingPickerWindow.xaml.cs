using Wpf.Ui.Controls;

namespace TruffleBites.UI.Features.Ratings;

public partial class RatingPickerWindow : FluentWindow
{
    public RatingPickerWindow(RatingPickerViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();

        // Focus the knob so the keyboard works straight away.
        Loaded += (_, _) => Knob.Focus();
    }
}