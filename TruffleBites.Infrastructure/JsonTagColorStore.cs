using System.IO;
using System.Text.Json;
using TruffleBites.Core.Abstractions;

namespace TruffleBites.Infrastructure;

public sealed class JsonTagColorStore(IAuthenticationService authentication) : ITagColorStore
{
    private string? PathForCurrentAccount() =>
        authentication.CurrentAccount is { } account
            ? Path.Combine(AppPaths.DataFolder, $"tag-colors-{account.Id}.json")
            : null;

    public async Task<IReadOnlyDictionary<int, string>> LoadAsync(CancellationToken ct = default)
    {
        var path = PathForCurrentAccount();
        if (path is null || !File.Exists(path))
            return new Dictionary<int, string>();

        try
        {
            await using var stream = File.OpenRead(path);
            return await JsonSerializer.DeserializeAsync<Dictionary<int, string>>(stream, cancellationToken: ct)
                   ?? new Dictionary<int, string>();
        }
        catch (Exception ex) when (ex is IOException or JsonException)
        {
            return new Dictionary<int, string>(); // unreadable file: colours just fall back to the defaults
        }
    }

    public async Task SaveAsync(IReadOnlyDictionary<int, string> colors, CancellationToken ct = default)
    {
        var path = PathForCurrentAccount()
            ?? throw new InvalidOperationException("Saving tag colours requires a logged-in user.");

        Directory.CreateDirectory(AppPaths.DataFolder);

        // Write beside the target first, so a crash can't leave a half-written file.
        var temp = path + ".tmp";
        await File.WriteAllTextAsync(temp, JsonSerializer.Serialize(colors), ct);
        File.Move(temp, path, overwrite: true);
    }
}