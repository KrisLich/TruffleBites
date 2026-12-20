using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Globalization;
using TMDbLib.Objects.Languages;
using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Domain;

namespace TruffleBites.UI.Features.Posters;

public sealed partial class PostersViewModel(MovieSummary movie, IPosterProvider provider, IUrlLauncher launcher)
    : ObservableObject
{
    private List<PosterTileViewModel> _all = [];

    public string MovieTitle => movie.Title;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoPosters))]
    private IReadOnlyList<PosterTileViewModel> _posters = [];

    [ObservableProperty]
    private IReadOnlyList<LanguageOption> _languages = [];

    [ObservableProperty]
    private LanguageOption? _selectedLanguage;

    [ObservableProperty]
    private string _countText = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoPosters))]
    private bool _isLoading;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoPosters))]
    private string? _errorMessage;

    public bool HasNoPosters => !IsLoading && ErrorMessage is null && Posters.Count == 0;

    partial void OnSelectedLanguageChanged(LanguageOption? value) => ApplyFilter();

    [RelayCommand]
    private async Task LoadAsync()
    {
        IsLoading = true;
        ErrorMessage = null;
        try
        {
            var found = await provider.GetPostersAsync(movie.Id);
            _all = found.Select(p => new PosterTileViewModel(p)).ToList();

            var groups = _all
                .GroupBy(t => t.LanguageCode)
                .OrderByDescending(g => g.Count())
                .ThenBy(g => g.Key)
                .ToList();

            Languages =
            [
                new LanguageOption(null, $"All languages ({_all.Count})"),
                .. groups.Select(g => new LanguageOption(g.Key, $"{LanguageLabel(g.Key)} ({g.Count()})"))
            ];

            SelectedLanguage = Languages[0];
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not load the posters: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void Open(PosterTileViewModel? tile)
    {
        if (tile is null)
            return;

        try
        {
            launcher.Open(tile.FullSizeUri);
            ErrorMessage = null;
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not open your browser ({ex.Message}). The link is {tile.FullSizeUri}";
        }
    }

    private void ApplyFilter()
    {
        var code = SelectedLanguage?.Code;

        Posters = code is null ? _all : _all.Where(t => t.LanguageCode == code).ToList();
        CountText = Posters.Count == 1 ? "1 poster" : $"{Posters.Count} posters";
    }

    private static string LanguageLabel(string code)
    {
        if (code.Length == 0)
            return "No text";

        try
        {
            return CultureInfo.GetCultureInfo(code).EnglishName;
        }
        catch (CultureNotFoundException)
        {
            return code.ToUpperInvariant();
        }
    }
}