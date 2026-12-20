using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Domain;
using TruffleBites.Core.Services;
using System.IO;

namespace TruffleBites.UI.Services;

public sealed class RatingsExporter(IAuthenticationService authentication, IFileDialogs files)
{
    public const string FileFilter = "TruffleBites ratings (*.json)|*.json";

    /// <summary>Asks where to save and writes the file. Returns a message for the user, or null if cancelled.</summary>
    public async Task<string?> ExportAsync(IEnumerable<MovieSummary> movies)
    {
        var account = authentication.CurrentAccount
            ?? throw new InvalidOperationException("Exporting requires a logged-in user.");

        var who = new string(account.Username.Where(char.IsLetterOrDigit).ToArray());
        var suggested = $"TruffleBites-ratings-{(who.Length > 0 ? who : "me")}-{DateTime.Now:yyyy-MM-dd}.json";

        var path = files.AskSavePath(suggested, FileFilter);
        if (path is null)
            return null;

        var export = RatingsFileFormat.CreateExport(account, movies, DateTimeOffset.Now);
        await File.WriteAllTextAsync(path, RatingsFileFormat.Serialize(export));

        return $"Exported {export.Movies.Count} ratings to {Path.GetFileName(path)}";
    }
}