using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.IO;
using TruffleBites.Core.Domain;
using TruffleBites.Core.Services;
using TruffleBites.UI.Features.Movies;
using TruffleBites.UI.Services;
using TruffleBites.UI.Shared;

namespace TruffleBites.UI.Features.Tags;

public sealed partial class TagsViewModel : ObservableObject
{
    private readonly TagStore _store;
    private readonly MovieDetailsBackfill _backfill;
    private readonly IMovieDetailsPresenter _presenter;
    private readonly IDialogService _dialogs;
    private CancellationTokenSource? _detailsCts;

    [ObservableProperty]
    private IReadOnlyList<ColorChoiceViewModel> _colorChoices = [];

    public TagsViewModel(
        TagStore store,
        MovieDetailsBackfill backfill,
        IMovieDetailsPresenter presenter,
        IDialogService dialogs)
    {
        _store = store;
        _backfill = backfill;
        _presenter = presenter;
        _dialogs = dialogs;

        _store.Changed += Rebuild;
        Rebuild();
    }

    [ObservableProperty]
    private IReadOnlyList<TagRowViewModel> _tags = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DeleteTagCommand))]
    private TagRowViewModel? _selectedTag;

    [ObservableProperty]
    private IReadOnlyList<TagMovieRowViewModel> _movies = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RemoveMovieCommand))]
    private TagMovieRowViewModel? _selectedMovie;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CreateTagCommand))]
    private string _newTagName = "";

    [ObservableProperty]
    private string _countText = "";

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private string? _statusMessage;

    [ObservableProperty]
    private string? _detailsProgress;

    partial void OnSelectedTagChanged(TagRowViewModel? value)
    {
        RebuildColorChoices();
        ShowMovies();
    }

    private void RebuildColorChoices()
    {
        if (SelectedTag is null)
        {
            ColorChoices = [];
            return;
        }

        var current = _store.ColorFor(SelectedTag.Id).Key;
        ColorChoices = TagPalette.All.Select(o => new ColorChoiceViewModel(o, o.Key == current)).ToList();
    }

    public async Task EnsureLoadedAsync()
    {
        IsLoading = true;
        ErrorMessage = null;
        try
        {
            await _store.EnsureLoadedAsync();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not load your tags: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        IsLoading = true;
        ErrorMessage = null;
        StatusMessage = null;
        try
        {
            await _store.RefreshAsync();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not load your tags: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanCreateTag))]
    private async Task CreateTagAsync()
    {
        var name = NewTagName.Trim();
        if (_store.NameExists(name))
        {
            ErrorMessage = $"You already have a tag called \"{name}\".";
            return;
        }

        try
        {
            var tag = await _store.CreateAsync(name);
            NewTagName = "";
            ErrorMessage = null;
            StatusMessage = $"Created the tag {tag.Name}";
            SelectedTag = Tags.FirstOrDefault(t => t.Id == tag.Id);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not create the tag: {ex.Message}";
        }
    }

    private bool CanCreateTag() => !string.IsNullOrWhiteSpace(NewTagName);

    [RelayCommand(CanExecute = nameof(CanDeleteTag))]
    private async Task DeleteTagAsync()
    {
        var row = SelectedTag!;

        var confirmed = await _dialogs.ConfirmAsync(
            "Delete tag",
            $"Delete the tag \"{row.Name}\"? Its list will also be deleted from your TMDB account. " +
            "The movies themselves are not affected.",
            "Delete");

        if (!confirmed)
            return;

        try
        {
            await _store.DeleteAsync(row.Id);
            ErrorMessage = null;
            StatusMessage = $"Deleted the tag {row.Name}";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not delete {row.Name}: {ex.Message}";
        }
    }

    private bool CanDeleteTag() => SelectedTag is not null;

    [RelayCommand(CanExecute = nameof(CanRemoveMovie))]
    private async Task RemoveMovieAsync()
    {
        var tag = SelectedTag!;
        var row = SelectedMovie!;
        try
        {
            await _store.RemoveMovieAsync(tag.Id, row.Id);
            ErrorMessage = null;
            StatusMessage = $"Removed {row.Title} from {tag.Name}";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not remove {row.Title}: {ex.Message}";
        }
    }

    private bool CanRemoveMovie() => SelectedTag is not null && SelectedMovie is not null;

    [RelayCommand]
    private void OpenDetails(TagMovieRowViewModel? row)
    {
        if (row is not null)
            _presenter.Show(row.ToSummary());
    }

    private void Rebuild()
    {
        var selectedId = SelectedTag?.Id;

        Tags = _store.Tags
    .Select(t => new TagRowViewModel(t, _store.MoviesIn(t.Id).Count, TagChipViewModel.From(t, _store)))
    .ToList();

        CountText = Tags.Count == 1 ? "1 tag" : $"{Tags.Count} tags";

        // New row objects, so selecting again also refreshes the movie list on the right.
        SelectedTag = Tags.FirstOrDefault(t => t.Id == selectedId);
    }

    [RelayCommand]
    private async Task SetColorAsync(ColorChoiceViewModel? choice)
    {
        if (choice is null || SelectedTag is null)
            return;

        try
        {
            await _store.SetColorAsync(SelectedTag.Id, choice.Key);
            ErrorMessage = null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ErrorMessage = $"Could not save the colour: {ex.Message}";
        }
    }

    private void ShowMovies()
    {
        SelectedMovie = null;

        if (SelectedTag is null)
        {
            Movies = [];
            return;
        }

        Movies = _store.MoviesIn(SelectedTag.Id)
            .OrderBy(m => m.Title)
            .Select(m => new TagMovieRowViewModel(m))
            .ToList();

        _ = LoadDetailsAsync(Movies);
    }

    private async Task LoadDetailsAsync(IReadOnlyList<TagMovieRowViewModel> rows)
    {
        _detailsCts?.Cancel();
        _detailsCts = new CancellationTokenSource();

        await _backfill.RunAsync(rows, text => DetailsProgress = text, _detailsCts.Token);
    }
}