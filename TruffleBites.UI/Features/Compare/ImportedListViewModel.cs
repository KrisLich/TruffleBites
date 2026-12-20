using TruffleBites.Core.Domain;

namespace TruffleBites.UI.Features.Compare;

public sealed class ImportedListViewModel(RatingsExport export)
{
    public RatingsExport Export => export;
    public int AccountId => export.AccountId;
    public string OwnerName => export.AccountName;
    public int MovieCount => export.Movies.Count;
    public string ExportedText => export.ExportedAt.ToLocalTime().ToString("d MMM yyyy");
}