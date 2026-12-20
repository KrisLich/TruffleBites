namespace TruffleBites.Core.Services;

/// <summary>The message is written for the user and can be shown as it is.</summary>
public sealed class RatingsFileException(string message) : Exception(message);