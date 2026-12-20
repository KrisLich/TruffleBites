namespace TruffleBites.UI.Messages;

public sealed record WatchlistChangedMessage(int MovieId, bool IsOnWatchlist);