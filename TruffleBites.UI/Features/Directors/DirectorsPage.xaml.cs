using System.Windows.Controls;

namespace TruffleBites.UI.Features.Directors;

public partial class DirectorsPage : Page
{
    public DirectorsPage(DirectorsViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();
    }
}