using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using TruffleBites.Core.Abstractions;

namespace TruffleBites.Infrastructure;

public sealed class DpapiSessionStore : ISessionStore
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "TruffleBites", "session.dat");

    public async Task<string?> LoadSessionIdAsync(CancellationToken ct = default)
    {
        if (!File.Exists(FilePath))
            return null;

        try
        {
            var encrypted = await File.ReadAllBytesAsync(FilePath, ct);
            var bytes = ProtectedData.Unprotect(encrypted, null, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(bytes);
        }
        catch (CryptographicException)
        {
            // Corrupt file, or written by a different Windows user: treat as "no session".
            return null;
        }
    }

    public async Task SaveSessionIdAsync(string sessionId, CancellationToken ct = default)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);

        var encrypted = ProtectedData.Protect(
            Encoding.UTF8.GetBytes(sessionId), null, DataProtectionScope.CurrentUser);

        await File.WriteAllBytesAsync(FilePath, encrypted, ct);
    }
    public Task ClearAsync(CancellationToken ct = default)
    {
        File.Delete(FilePath); // no-op if the file doesn't exist
        return Task.CompletedTask;
    }
}
