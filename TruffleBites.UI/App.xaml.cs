using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Windows;
using System.Windows.Media;
using TruffleBites.Core.Abstractions;
using TruffleBites.Infrastructure;
using TruffleBites.UI.Features.Setup;
using Wpf.Ui.Appearance;

namespace TruffleBites.UI;

public partial class App : Application
{
    private readonly GlobalExceptionHandler _exceptionHandler = new();
    private IHost? _host;

    public App()
    {
        _exceptionHandler.Register(this);
    }
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // The key window may be the only window for a moment. Without this, WPF would exit
        // the app as soon as it closes. We switch back once the real first window is open.
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        // The accent has to be set right before the theme is applied, or it gets ignored.
        ApplicationAccentColorManager.Apply(Color.FromRgb(0x8B, 0x5C, 0xF6), ApplicationTheme.Dark);
        ApplicationThemeManager.Apply(ApplicationTheme.Dark, Wpf.Ui.Controls.WindowBackdropType.Mica);

        try
        {
            var builder = Host.CreateApplicationBuilder(e.Args);

            var keyStore = new DpapiApiKeyStore();
            var validator = new TmdbApiKeyValidator();

            var apiKey = await ApiKeyBootstrapper.ResolveAsync(keyStore, validator, new ShellUrlLauncher());
            if (apiKey is null)
            {
                Shutdown(); // the user chose Quit
                return;
            }

            builder.Services.AddSingleton<IApiKeyStore>(keyStore);
            builder.Services.AddSingleton<IApiKeyValidator>(validator);
            builder.Services.AddInfrastructure(apiKey).AddPresentation();

            _host = builder.Build();
            await _host.StartAsync();

            await _host.Services.GetRequiredService<ShellCoordinator>().StartAsync();

            ShutdownMode = ShutdownMode.OnLastWindowClose;
        }
        catch (Exception ex)
        {
            _exceptionHandler.ReportFatal(ex);
            Shutdown(1);
        }
    }
    protected override void OnExit(ExitEventArgs e)
    {
        _host?.Dispose();
        base.OnExit(e);
    }
}
