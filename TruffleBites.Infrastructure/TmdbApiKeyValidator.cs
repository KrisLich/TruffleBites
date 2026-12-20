using System.Net;
using System.Net.Http;
using TruffleBites.Core.Abstractions;

namespace TruffleBites.Infrastructure;

public sealed class TmdbApiKeyValidator : IApiKeyValidator
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(8) };

    public async Task<ApiKeyCheck> CheckAsync(string apiKey, CancellationToken ct = default)
    {
        try
        {
            // A cheap request that every valid key can make.
            var url = $"https://api.themoviedb.org/3/configuration?api_key={Uri.EscapeDataString(apiKey)}";
            using var response = await Http.GetAsync(url, ct);

            return response.StatusCode switch
            {
                HttpStatusCode.OK => ApiKeyCheck.Valid,
                HttpStatusCode.Unauthorized => ApiKeyCheck.Invalid,
                _ => ApiKeyCheck.Unreachable
            };
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return ApiKeyCheck.Unreachable;
        }
    }
}