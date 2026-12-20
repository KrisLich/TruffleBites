using TruffleBites.Core.Domain;

namespace TruffleBites.UI.Shared;

public interface IDetailsTarget
{
    int Id { get; }
    void ApplyDetails(MovieDetails details);
}