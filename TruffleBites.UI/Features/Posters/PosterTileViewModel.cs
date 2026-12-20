using TruffleBites.Core.Domain;

namespace TruffleBites.UI.Features.Posters;

public sealed class PosterTileViewModel(PosterImage poster)
{
    public Uri ThumbnailUri => poster.ThumbnailUri;
    public Uri FullSizeUri => poster.FullSizeUri;

    /// <summary>"" means a poster without text.</summary>
    public string LanguageCode =>
        poster.Language is { Length: > 0 } language && language != "xx" ? language : "";

    public string LanguageBadge => LanguageCode.Length == 0 ? "No text" : LanguageCode.ToUpperInvariant();
    public string Caption => $"{LanguageBadge}  ·  {poster.Width}×{poster.Height}";
}