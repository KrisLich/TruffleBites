namespace TruffleBites.Core.Domain;

public sealed record PosterImage(
    Uri ThumbnailUri,
    Uri FullSizeUri,
    string? Language,
    int Width,
    int Height,
    double VoteAverage);