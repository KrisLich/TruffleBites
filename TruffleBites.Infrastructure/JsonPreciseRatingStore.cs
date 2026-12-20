using System.IO;
using System.Text.Json;
using TruffleBites.Core.Abstractions;

namespace TruffleBites.Infrastructure;

public sealed class JsonPreciseRatingStore(IAuthenticationService authentication) : IPreciseRatingStore
{
    private string? PathForCurrentAccount() =>
        authentication.CurrentAccount is { } account
            ? Path.Combine(AppPaths.DataFolder, $"precise-ratings-{account.Id}.json")
            : null;

    public async Task<IReadOnlyDictionary<int, double>> LoadAsync(CancellationToken ct = default)
    {
        var path = PathForCurrentAccount();
        if (path is null || !File.Exists(path))
            return new Dictionary<int, double>();

        try
        {
            await using var stream = File.OpenRead(path);
            return await JsonSerializer.DeserializeAsync<Dictionary<int, double>>(stream, cancellationToken: ct)
                   ?? new Dictionary<int, double>();
        }
        catch (Exception ex) when (ex is IOException or JsonException)
        {
            return new Dictionary<int, double>(); // unreadable file: ratings fall back to TMDB's values
        }
    }

    public async Task SaveAsync(IReadOnlyDictionary<int, double> ratings, CancellationToken ct = default)
    {
        var path = PathForCurrentAccount()
            ?? throw new InvalidOperationException("Saving exact ratings requires a logged-in user.");

        Directory.CreateDirectory(AppPaths.DataFolder);

        // Write beside the target first, so a crash can't leave a half-written file.
        var temp = path + ".tmp";
        await File.WriteAllTextAsync(temp, JsonSerializer.Serialize(ratings), ct);
        File.Move(temp, path, overwrite: true);
    }
}