using System.IO;
using System.Text.Json;
using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Domain;

namespace TruffleBites.Infrastructure;

public sealed class JsonPinnedPeopleStore(IAuthenticationService authentication) : IPinnedPeopleStore
{
    // Actors keep the file name they already had, so existing pins carry over.
    private string? PathFor(PersonRole role)
    {
        if (authentication.CurrentAccount is not { } account)
            return null;

        var kind = role == PersonRole.Director ? "directors" : "actors";
        return Path.Combine(AppPaths.DataFolder, $"pinned-{kind}-{account.Id}.json");
    }

    public async Task<IReadOnlyList<PersonSummary>> LoadAsync(PersonRole role, CancellationToken ct = default)
    {
        var path = PathFor(role);
        if (path is null || !File.Exists(path))
            return [];

        try
        {
            await using var stream = File.OpenRead(path);
            return await JsonSerializer.DeserializeAsync<List<PersonSummary>>(stream, cancellationToken: ct) ?? [];
        }
        catch (Exception ex) when (ex is IOException or JsonException)
        {
            return []; // unreadable file: start with nobody pinned
        }
    }

    public async Task SaveAsync(PersonRole role, IReadOnlyList<PersonSummary> people, CancellationToken ct = default)
    {
        var path = PathFor(role)
            ?? throw new InvalidOperationException("Saving pinned people requires a logged-in user.");

        Directory.CreateDirectory(AppPaths.DataFolder);

        // Write beside the target first, so a crash can't leave a half-written file.
        var temp = path + ".tmp";
        await File.WriteAllTextAsync(temp, JsonSerializer.Serialize(people), ct);
        File.Move(temp, path, overwrite: true);
    }
}