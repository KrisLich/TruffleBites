using System;
using System.Collections.Generic;
using System.Text;

namespace TruffleBites.Core.Domain;

public sealed record MovieSearchResult(
    int Id,
    string Title,
    int? ReleaseYear,
    string? Overview,
    Uri? PosterUri,
    double? UserRating,
    bool IsOnWatchlist,
    IReadOnlyList<string>? Genres = null,
    double CommunityRating = 0);