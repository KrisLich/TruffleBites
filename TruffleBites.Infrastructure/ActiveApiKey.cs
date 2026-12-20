namespace TruffleBites.Infrastructure;

/// <summary>The key this run of the app is using (whether typed in or from configuration).</summary>
public sealed record ActiveApiKey(string Value);