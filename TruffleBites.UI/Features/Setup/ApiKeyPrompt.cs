using System.Windows;
using TruffleBites.Core.Abstractions;

namespace TruffleBites.UI.Features.Setup;

public sealed class ApiKeyPrompt(IApiKeyStore store, IApiKeyValidator validator, IUrlLauncher launcher)
{
    /// <summary>Shows the key window. Returns the key that was saved, or null if the user cancelled.</summary>
    public string? Show(string? message = null, string cancelText = "Cancel", Window? owner = null)
    {
        var viewModel = new ApiKeySetupViewModel(store, validator, launcher, message, cancelText);
        var window = new ApiKeySetupWindow(viewModel)
        {
            Owner = owner,
            WindowStartupLocation = owner is null
                ? WindowStartupLocation.CenterScreen
                : WindowStartupLocation.CenterOwner
        };

        viewModel.Completed += window.Close;
        window.ShowDialog();

        return viewModel.SavedKey;
    }
}