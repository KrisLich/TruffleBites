using System.Windows.Controls;

namespace TruffleBites.UI.Features.Actors;

public partial class ActorsPage : Page
{
    public ActorsPage(ActorsViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();
    }
}