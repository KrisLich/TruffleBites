using System.Windows.Input;
using TruffleBites.UI.Shared;
using Wpf.Ui.Controls;

namespace TruffleBites.UI.Features.Posters;

public partial class PostersWindow : FluentWindow
{
    public PostersWindow(PostersViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();
        Loaded += (_, _) => viewModel.LoadCommand.Execute(null);
    }

    private void OnPreviewMouseWheel(object sender, MouseWheelEventArgs e) =>
        ScrollWheel.Forward(sender, e);
}