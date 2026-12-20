using System;
using System.Collections.Generic;
using System.Text;
using TruffleBites.Core.Domain;

namespace TruffleBites.Core.Abstractions;

public interface IMovieSearchProvider
{
    Task<IReadOnlyList<MovieSearchResult>> SearchAsync(string query, CancellationToken ct = default);
}
