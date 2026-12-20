using System;
using System.Collections.Generic;
using System.Text;
using TruffleBites.Core.Domain;

namespace TruffleBites.Core.Abstractions
{
    public interface IRatedMoviesProvider
    {
        Task<IReadOnlyList<RatedMovie>> GetRatedMoviesAsync(CancellationToken ct = default);
    }
}
