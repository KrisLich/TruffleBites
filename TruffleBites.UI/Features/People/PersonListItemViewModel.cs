using TruffleBites.Core.Domain;

namespace TruffleBites.UI.Features.People;

public sealed class PersonListItemViewModel(PersonSummary person, Uri? photoUri)
{
    public PersonSummary Person => person;
    public int Id => person.Id;
    public string Name => person.Name;
    public string? KnownFor => person.KnownFor;
    public Uri? PhotoUri => photoUri;
}