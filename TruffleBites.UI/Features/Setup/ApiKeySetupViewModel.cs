using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Domain;

namespace TruffleBites.UI.Features.Setup;

public sealed partial class ApiKeySetupViewModel(
    IApiKeyStore store,
    IApiKeyValidator validator,
    IUrlLauncher launcher,
    string? initialMessage,
    string cancelText) : ObservableObject
{
    public string CancelText => cancelText;

    /// <summary>The key that was verified and saved, or null if the window was cancelled.</summary>
    public string? SavedKey { get; private set; }

    public event Action? Completed;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private string _apiKey = "";

    [ObservableProperty]
    private string? _message = initialMessage;

    [ObservableProperty]
    private bool _isBusy;

    [RelayCommand]
    private void OpenTmdbSettings()
    {
        try
        {
            launcher.Open(new Uri("https://www.themoviedb.org/settings/api"));
        }
        catch (Exception)
        {
            Message = "Could not open your browser. On themoviedb.org, go to Settings, then API.";
        }
    }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        var key = ApiKeyFormat.Clean(ApiKey);

        if (ApiKeyFormat.Problem(key) is { } problem)
        {
            Message = problem;
            return;
        }

        IsBusy = true;
        Message = null;
        try
        {
            switch (await validator.CheckAsync(key))
            {
                case ApiKeyCheck.Valid:
                    store.Save(key);
                    SavedKey = key;
                    Completed?.Invoke();
                    break;

                case ApiKeyCheck.Invalid:
                    Message = "TMDB did not accept this key. Check that you copied the \"API Key\" in full.";
                    break;

                default:
                    Message = "Could not reach TMDB to check the key. Check your internet connection and try again.";
                    break;
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanSave() => !string.IsNullOrWhiteSpace(ApiKey);

    [RelayCommand]
    private void Cancel() => Completed?.Invoke();
}