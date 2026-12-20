namespace TruffleBites.UI.Features.People;

public enum StatusFilter { All, Seen, NotSeen, OnWatchlist }

public sealed record StatusFilterOption(StatusFilter Filter, string Label);