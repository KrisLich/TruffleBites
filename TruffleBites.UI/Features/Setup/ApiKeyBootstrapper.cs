using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Domain;

namespace TruffleBites.UI.Features.Setup;

internal static class ApiKeyBootstrapper
{
    /// <summary>Finds a usable key at startup, asking the user if there isn't one. Null means "quit".</summary>
    public static async Task<string?> ResolveAsync(
        IApiKeyStore store, IApiKeyValidator validator, IUrlLauncher launcher)
    {
        var key = store.Load();
        string? message = null;

        if (!string.IsNullOrWhiteSpace(key))
        {
            // Only a definite "no" sends the user back to the window; offline, we just carry on.
            if (await validator.CheckAsync(key) != ApiKeyCheck.Invalid)
                return key;

            message = "TMDB rejected the saved API key. Please enter a new one.";
        }

        return new ApiKeyPrompt(store, validator, launcher).Show(message, cancelText: "Quit");
    }
}