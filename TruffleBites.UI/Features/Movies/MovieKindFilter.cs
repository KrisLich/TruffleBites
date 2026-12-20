namespace TruffleBites.UI.Features.Movies;

public enum MovieKind { All, Animated, LiveAction }

public sealed record MovieKindOption(MovieKind Kind, string Label);