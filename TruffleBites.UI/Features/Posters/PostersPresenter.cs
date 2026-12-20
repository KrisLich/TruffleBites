using System.Windows;
using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Domain;

namespace TruffleBites.UI.Features.Posters;

public sealed class PostersPresenter(IPosterProvider provider, IUrlLauncher launcher) : IPostersPresenter
{
    public void Show(MovieSummary movie)
    {
        // Usually the details window this was opened from.
        var owner = Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive)
                    ?? Application.Current.MainWindow;

        var window = new PostersWindow(new PostersViewModel(movie, provider, launcher)) { Owner = owner };
        window.ShowDialog();
    }
}