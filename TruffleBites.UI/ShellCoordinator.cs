using Microsoft.Extensions.DependencyInjection;
using System.Windows;
using TruffleBites.Core.Abstractions;
using TruffleBites.UI.Features.Login;

namespace TruffleBites.UI;

public sealed class ShellCoordinator(IAuthenticationService authentication, IServiceProvider services)
{
    public async Task StartAsync()
    {
        if (await authentication.TryRestoreSessionAsync() is not null)
            ShowMainWindow();
        else
            ShowLoginWindow();
    }

    private void ShowLoginWindow()
    {
        var scope = services.CreateScope();
        var window = scope.ServiceProvider.GetRequiredService<LoginWindow>();
        var viewModel = scope.ServiceProvider.GetRequiredService<LoginViewModel>();

        viewModel.LoginSucceeded += () =>
        {
            ShowMainWindow(); // open the next window BEFORE closing this one,
            window.Close();   // or WPF sees "last window closed" and exits the app
            scope.Dispose();
        };

        Application.Current.MainWindow = window;
        window.Show();
    }

    private void ShowMainWindow()
    {
        var scope = services.CreateScope();
        var window = scope.ServiceProvider.GetRequiredService<MainWindow>();
        var viewModel = scope.ServiceProvider.GetRequiredService<MainViewModel>();

        viewModel.SignedOut += () =>
        {
            ShowLoginWindow();
            window.Close();
            scope.Dispose();
        };

        Application.Current.MainWindow = window;
        window.Show();
    }
}
