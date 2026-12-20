using System.IO;
using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Domain;
using TruffleBites.Core.Services;

namespace TruffleBites.Infrastructure;

public sealed class JsonImportedListStore : IImportedListStore
{
    private static readonly string Folder = Path.Combine(AppPaths.DataFolder, "imports");

    public async Task<IReadOnlyList<RatingsExport>> LoadAllAsync(CancellationToken ct = default)
    {
        if (!Directory.Exists(Folder))
            return [];

        var lists = new List<RatingsExport>();
        foreach (var path in Directory.EnumerateFiles(Folder, "*.json"))
        {
            try
            {
                lists.Add(RatingsFileFormat.Parse(await File.ReadAllTextAsync(path, ct)));
            }
            catch (Exception ex) when (ex is RatingsFileException or IOException)
            {
                // An unreadable or damaged file just doesn't show up.
            }
        }

        return lists.OrderBy(l => l.AccountName, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    public async Task SaveAsync(RatingsExport export, CancellationToken ct = default)
    {
        Directory.CreateDirectory(Folder);

        var path = PathFor(export.AccountId);
        var temp = path + ".tmp";

        // Write beside the target first, so a crash can't leave a half-written list.
        await File.WriteAllTextAsync(temp, RatingsFileFormat.Serialize(export), ct);
        File.Move(temp, path, overwrite: true);
    }

    public Task DeleteAsync(int accountId, CancellationToken ct = default)
    {
        File.Delete(PathFor(accountId)); // no-op if it doesn't exist
        return Task.CompletedTask;
    }

    private static string PathFor(int accountId) => Path.Combine(Folder, $"account-{accountId}.json");
}