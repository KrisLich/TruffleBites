using System;
using System.Collections.Generic;
using System.Text;
using TruffleBites.Core.Domain;

namespace TruffleBites.Core.Abstractions;

public interface IMovieDetailsProvider
{
    Task<MovieDetails> GetDetailsAsync(int movieId, CancellationToken ct = default);
}
