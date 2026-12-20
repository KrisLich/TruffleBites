using TruffleBites.Core.Domain;
using TruffleBites.UI.Shared;

namespace TruffleBites.UI.Features.Watchlist;

public sealed class WatchlistRowViewModel(WatchlistMovie movie) : MovieItemViewModel(movie.ToSummary());