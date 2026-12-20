using System.Text.RegularExpressions;

namespace TruffleBites.Core.Domain;

public static class ApiKeyFormat
{
    /// <summary>Removes the whitespace and quotes that come along when copying.</summary>
    public static string Clean(string? raw) => (raw ?? "").Trim().Trim('"', '\'', ' ');

    /// <summary>Returns a friendly explanation if the text can't be an API key, otherwise null.</summary>
    public static string? Problem(string key)
    {
        if (key.Length == 0)
            return "Paste your TMDB API key first.";

        // TMDB's other credential, the long "Read Access Token", is a different thing.
        if (key.StartsWith("eyJ", StringComparison.Ordinal) || key.Length > 40)
            return "That looks like the Read Access Token. TruffleBites needs the shorter \"API Key\" (32 characters) from the same page.";

        if (!Regex.IsMatch(key, "^[0-9a-fA-F]{32}$"))
            return "An API key is 32 letters and digits (0-9 and a-f). Check that you copied all of it.";

        return null;
    }
}