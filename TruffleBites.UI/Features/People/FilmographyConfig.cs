using TruffleBites.Core.Domain;

namespace TruffleBites.UI.Features.People;

/// <summary>What differs between the Actors page and the Directors page.</summary>
public sealed record FilmographyConfig(
    PersonRole Role,
    string Heading,
    string Subtitle,
    string SearchPlaceholder,
    string EmptyHint,
    bool ShowSelfOption,
    bool ShowRoleColumn);