namespace TruffleBites.Core.Abstractions;

public interface IApiKeyStore
{
    string? Load();
    void Save(string apiKey);
    void Clear();
}