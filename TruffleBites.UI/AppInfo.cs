using System.Reflection;
using TruffleBites.Infrastructure;

namespace TruffleBites.UI;

public static class AppInfo
{
    public static string Version { get; } = ReadVersion();

    public static string DataFolder => AppPaths.DataFolder;

    private static string ReadVersion()
    {
        var informational = typeof(AppInfo).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;

        // The SDK appends "+<commit hash>"; we only want the number.
        return informational?.Split('+')[0] ?? "dev";
    }
}