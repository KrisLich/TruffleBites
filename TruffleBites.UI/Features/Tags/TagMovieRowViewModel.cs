using TruffleBites.Core.Domain;
using TruffleBites.UI.Shared;

namespace TruffleBites.UI.Features.Tags;

public sealed class TagMovieRowViewModel(MovieSummary movie) : MovieItemViewModel(movie);