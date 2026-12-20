using System;
using System.Collections.Generic;
using System.Text;

namespace TruffleBites.Core.Domain;

public sealed record CastMember(string Name, string? Character, Uri? PhotoUri);

public sealed record MovieDetails(
    int Id,
    int? RuntimeMinutes,
    string? Director,
    string? Overview,
    Uri? PosterUri,
    IReadOnlyList<CastMember> Cast,
    string? Tagline = null);