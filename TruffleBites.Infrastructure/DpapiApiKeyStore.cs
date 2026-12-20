using System.IO;
using System.Security.Cryptography;
using System.Text;
using TruffleBites.Core.Abstractions;

namespace TruffleBites.Infrastructure;

public sealed class DpapiApiKeyStore : IApiKeyStore
{
    private static readonly string FilePath = Path.Combine(AppPaths.DataFolder, "apikey.dat");

    public string? Load()
    {
        if (!File.Exists(FilePath))
            return null;

        try
        {
            var bytes = ProtectedData.Unprotect(File.ReadAllBytes(FilePath), null, DataProtectionScope.CurrentUser);
            var key = Encoding.UTF8.GetString(bytes).Trim();
            return key.Length > 0 ? key : null;
        }
        catch (Exception ex) when (ex is CryptographicException or IOException)
        {
            return null; // unreadable file: behave as if no key was saved
        }
    }

    public void Save(string apiKey)
    {
        Directory.CreateDirectory(AppPaths.DataFolder);

        var encrypted = ProtectedData.Protect(
            Encoding.UTF8.GetBytes(apiKey), null, DataProtectionScope.CurrentUser);

        File.WriteAllBytes(FilePath, encrypted);
    }

    public void Clear() => File.Delete(FilePath); // no-op if it doesn't exist
}