namespace TruffleBites.UI.Features.Posters;

/// <summary>A null code means "all languages".</summary>
public sealed record LanguageOption(string? Code, string Label);