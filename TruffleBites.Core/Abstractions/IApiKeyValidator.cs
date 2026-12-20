namespace TruffleBites.Core.Abstractions;

public enum ApiKeyCheck
{
    Valid,
    Invalid,
    /// <summary>No answer from TMDB (offline, timeout): we can't say either way.</summary>
    Unreachable
}

public interface IApiKeyValidator
{
    Task<ApiKeyCheck> CheckAsync(string apiKey, CancellationToken ct = default);
}