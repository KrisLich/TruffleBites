namespace TruffleBites.Core.Domain;

public sealed record Tag(int Id, string Name, string? Description);

public sealed record TagContents(Tag Tag, IReadOnlyList<MovieSummary> Movies);