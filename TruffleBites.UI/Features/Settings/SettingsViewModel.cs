using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using TruffleBites.Core.Abstractions;
using TruffleBites.UI.Features.Setup;
using TruffleBites.Infrastructure;
using TruffleBites.UI.Messages;
using TruffleBites.UI.Services;

namespace TruffleBites.UI.Features.Settings;

public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly IAuthenticationService _authentication;
    private readonly IApiKeyStore _keyStore;
    private readonly IApiKeyValidator _validator;
    private readonly ActiveApiKey _activeKey;
    private readonly ApiKeyPrompt _prompt;
    private readonly IMovieDetailsCache _cache;
    private readonly IDialogService _dialogs;
    private readonly IMessenger _messenger;

    public SettingsViewModel(
        IAuthenticationService authentication,
        IApiKeyStore keyStore,
        IApiKeyValidator validator,
        ActiveApiKey activeKey,
        ApiKeyPrompt prompt,
        IMovieDetailsCache cache,
        IDialogService dialogs,
        IMessenger messenger)
    {
        _authentication = authentication;
        _keyStore = keyStore;
        _validator = validator;
        _activeKey = activeKey;
        _prompt = prompt;
        _cache = cache;
        _dialogs = dialogs;
        _messenger = messenger;

        HasStoredKey = keyStore.Load() is not null;
        KeyDisplay = Mask(activeKey.Value);
        KeySource = HasStoredKey ? "Entered in this app" : "From the configuration file";
        RefreshCacheSize();
    }

    public string AccountName => _authentication.CurrentAccount?.DisplayName ?? "";
    public string AccountUsername => $"@{_authentication.CurrentAccount?.Username}";
    public string VersionText => $"TruffleBites {AppInfo.Version}";

    [ObservableProperty]
    private string _keyDisplay = "";

    [ObservableProperty]
    private string _keySource = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RemoveKeyCommand))]
    private bool _hasStoredKey;

    [ObservableProperty]
    private string _cacheSizeText = "";

    [ObservableProperty]
    private string? _statusMessage;

    [ObservableProperty]
    private string? _errorMessage;

    [RelayCommand]
    private void SignOut() => _messenger.Send(new SignOutRequestedMessage());

    [RelayCommand]
    private async Task ChangeKeyAsync()
    {
        ClearMessages();

        var saved = _prompt.Show(cancelText: "Cancel", owner: Application.Current.MainWindow);
        if (saved is null)
            return;

        HasStoredKey = true;
        KeyDisplay = Mask(saved);
        KeySource = "Entered in this app";

        await OfferRestartAsync("Your new key is saved and will be used the next time TruffleBites starts.");
    }

    [RelayCommand]
    private async Task TestKeyAsync()
    {
        ClearMessages();

        switch (await _validator.CheckAsync(_activeKey.Value))
        {
            case ApiKeyCheck.Valid:
                StatusMessage = "TMDB accepts the key this session is using.";
                break;
            case ApiKeyCheck.Invalid:
                ErrorMessage = "TMDB rejected the key. Use Change to enter a new one.";
                break;
            default:
                ErrorMessage = "Could not reach TMDB to check the key. Are you online?";
                break;
        }
    }

    [RelayCommand(CanExecute = nameof(HasStoredKey))]
    private async Task RemoveKeyAsync()
    {
        ClearMessages();

        var confirmed = await _dialogs.ConfirmAsync(
            "Remove API key",
            "Remove the key you entered? TruffleBites will ask for one again the next time it starts " +
            "(unless a key is set in the configuration file).",
            "Remove");

        if (!confirmed)
            return;

        _keyStore.Clear();
        HasStoredKey = false;
        KeySource = "Removed (takes effect after a restart)";

        await OfferRestartAsync("The saved key is removed.");
    }

    [RelayCommand]
    private async Task ClearCacheAsync()
    {
        ClearMessages();

        var confirmed = await _dialogs.ConfirmAsync(
            "Clear cache",
            "Delete the saved movie details (director, runtime, synopsis, cast)? " +
            "They are downloaded again when needed.",
            "Clear");

        if (!confirmed)
            return;

        _cache.Clear();
        RefreshCacheSize();
        StatusMessage = "Cache cleared.";
    }

    [RelayCommand]
    private void OpenDataFolder()
    {
        try
        {
            Directory.CreateDirectory(AppInfo.DataFolder);
            Process.Start(new ProcessStartInfo(AppInfo.DataFolder) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not open the folder ({ex.Message}). It is {AppInfo.DataFolder}";
        }
    }

    [RelayCommand]
    private void CopyDiagnostics()
    {
        ClearMessages();

        var text = string.Join(Environment.NewLine,
            VersionText,
            $"Windows: {RuntimeInformation.OSDescription}",
            $".NET: {RuntimeInformation.FrameworkDescription}",
            $"TMDB key: {KeySource}");

        try
        {
            Clipboard.SetText(text);
            StatusMessage = "Diagnostic info copied. It does not contain your key or account.";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not copy to the clipboard: {ex.Message}";
        }
    }

    private async Task OfferRestartAsync(string message)
    {
        var restart = await _dialogs.ConfirmAsync("Restart TruffleBites?", $"{message} Restart now?", "Restart");

        if (!restart)
        {
            StatusMessage = message;
            return;
        }

        Process.Start(new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = true });
        Application.Current.Shutdown();
    }

    private void RefreshCacheSize() => CacheSizeText = FormatSize(_cache.GetSizeInBytes());

    private void ClearMessages()
    {
        StatusMessage = null;
        ErrorMessage = null;
    }

    private static string Mask(string key) =>
        key.Length >= 4 ? new string('•', 28) + key[^4..] : "••••";

    private static string FormatSize(long bytes) => bytes switch
    {
        < 1024 => $"{bytes} B",
        < 1024 * 1024 => $"{bytes / 1024.0:F0} KB",
        _ => $"{bytes / 1024.0 / 1024.0:F1} MB"
    };
}