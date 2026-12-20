using CommunityToolkit.Mvvm.ComponentModel;
using System.IO;
using TruffleBites.Core.Domain;
using TruffleBites.UI.Formatting;
using TruffleBites.Core.Services;

namespace TruffleBites.UI.Shared;

/// <summary>What every movie row has in common, whether it comes from Rated or the Watchlist.</summary>
public abstract partial class MovieItemViewModel(MovieSummary summary) : ObservableObject, IDetailsTarget
{
    protected MovieSummary Summary { get; } = summary;

    public bool IsAnimated => GenreRules.IsAnimated(Summary.Genres);

    public int Id => Summary.Id;
    public string Title => Summary.Title;
    public int? Year => Summary.ReleaseYear;
    public double CommunityRating => Summary.CommunityRating;
    public string Genres => string.Join(", ", Summary.Genres);
    public Uri? PosterUri => Summary.PosterUri;

    [ObservableProperty]
    private string _tagsText = "";

    [ObservableProperty]
    private IReadOnlyList<TagChipViewModel> _tagChips = [];

    public void SetTags(IReadOnlyList<TagChipViewModel> chips)
    {
        TagChips = chips;
        TagsText = string.Join(", ", chips.Select(c => c.Name)); // still used by search and sorting
    }

    [ObservableProperty]
    private string? _director;

    [ObservableProperty]
    private bool _isFavorite;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RuntimeText))]
    private int? _runtimeMinutes;

    public string RuntimeText => RuntimeFormat.Format(RuntimeMinutes);

    public virtual MovieSummary ToSummary() => Summary;

    public void ApplyDetails(MovieDetails details)
    {
        Director = details.Director;
        RuntimeMinutes = details.RuntimeMinutes;
    }

    public bool Matches(string text) =>
    TextSearch.Contains(Title, text)
    || TextSearch.Contains(Genres, text)
    || TextSearch.Contains(TagsText, text)
    || TextSearch.Contains(Director, text);
}