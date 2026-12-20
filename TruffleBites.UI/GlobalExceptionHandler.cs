using System.IO;
using System.Windows;
using System.Windows.Threading;
using System.Text.RegularExpressions;

namespace TruffleBites.UI;

public sealed class GlobalExceptionHandler
{
    private static readonly Regex KeyPattern = new(@"api_key=[0-9a-fA-F]{32}", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static string Redact(string text) => KeyPattern.Replace(text, "api_key=***");

    private static readonly string LogPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "TruffleBites", "crash.log");

    public void Register(Application app)
    {
        app.DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
    }

    /// <summary>For failures during startup, when there is nothing left to keep running.</summary>
    public void ReportFatal(Exception ex)
    {
        Log(ex, "Startup (fatal)");
        ShowError(ex);
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Log(e.Exception, "UI thread");
        ShowError(e.Exception);
        e.Handled = true; // keep running; the action that failed is simply abandoned
    }

    private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        // The runtime is already going down; all we can do is leave a trace.
        Log(e.ExceptionObject as Exception, "AppDomain (fatal)");
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        Log(e.Exception, "Unobserved task");
        e.SetObserved();
    }

    private static void ShowError(Exception ex) =>
    MessageBox.Show(
        $"Something went wrong:\n\n{Redact(ex.Message)}\n\nDetails were written to:\n{LogPath}",
        "TruffleBites",
        MessageBoxButton.OK,
        MessageBoxImage.Error);

    private static void Log(Exception? ex, string source)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);

            File.AppendAllText(LogPath, Redact(
                $"[{DateTimeOffset.Now:O}] {source}{Environment.NewLine}{ex}{Environment.NewLine}{Environment.NewLine}"));
        }
        catch
        {
            // Logging must never be the thing that crashes the app.
        }
    }
}
