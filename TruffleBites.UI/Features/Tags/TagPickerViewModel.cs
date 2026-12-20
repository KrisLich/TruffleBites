using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TruffleBites.Core.Domain;
using TruffleBites.Core.Services;

namespace TruffleBites.UI.Features.Tags;

public sealed partial class TagPickerViewModel(MovieSummary movie, TagStore store) : ObservableObject
{
    public string MovieTitle => movie.Title;
    public ObservableCollection<TagChoiceViewModel> Choices { get; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CreateTagCommand))]
    private string _newTagName = "";

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string? _errorMessage;

    public event Action? Completed;

    [RelayCommand]
    private async Task LoadAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            await store.EnsureLoadedAsync();

            var current = store.TagsFor(movie.Id).Select(t => t.Id).ToHashSet();
            Choices.Clear();
            foreach (var tag in store.Tags)
                Choices.Add(new TagChoiceViewModel(tag, current.Contains(tag.Id)));
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not load your tags: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanCreateTag))]
    private async Task CreateTagAsync()
    {
        var name = NewTagName.Trim();
        if (store.NameExists(name))
        {
            ErrorMessage = $"You already have a tag called \"{name}\".";
            return;
        }

        try
        {
            var tag = await store.CreateAsync(name);
            Choices.Add(new TagChoiceViewModel(tag, isChecked: true)); // tick it for this movie
            NewTagName = "";
            ErrorMessage = null;
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not create the tag: {ex.Message}";
        }
    }

    private bool CanCreateTag() => !string.IsNullOrWhiteSpace(NewTagName);

    [RelayCommand]
    private async Task SaveAsync()
    {
        IsBusy = true;
        try
        {
            var chosen = Choices.Where(c => c.IsChecked).Select(c => c.Tag.Id).ToList();
            await store.SetMovieTagsAsync(movie, chosen);
            Completed?.Invoke();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not save the tags: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void Cancel() => Completed?.Invoke();
}