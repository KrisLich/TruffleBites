using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TruffleBites.Core.Domain;

namespace TruffleBites.UI.Features.Ratings;

public sealed partial class RatingPickerViewModel : ObservableObject
{
    public RatingPickerViewModel(string movieTitle, double? current)
    {
        MovieTitle = movieTitle;
        _value = current is { } c ? RatingScale.RoundToPrecise(c) : 0;
    }

    public string MovieTitle { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ValueText), nameof(WarningText), nameof(HasWarning))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private double _value;
    public string ValueText => Exact.ToString("0.0");

    private double Exact => RatingScale.RoundToPrecise(Value);

    public string WarningText =>
        Exact < RatingScale.PreciseMin
            ? "Turn the knob to choose a score."
            : RatingScale.IsValid(Exact)
                ? ""
                : $"TMDB only accepts half points, so it will store {RatingScale.ToTmdb(Exact):0.0}. " +
                  $"Your exact score of {Exact:0.0} is kept in TruffleBites.";

    public bool HasWarning => WarningText.Length > 0;

    /// <summary>The chosen rating, or null if the window was cancelled.</summary>
    public double? Result { get; private set; }

    public event Action? Completed;

    [RelayCommand(CanExecute = nameof(CanSave))]
    private void Save()
    {
        Result = Exact;
        Completed?.Invoke();
    }

    private bool CanSave() => Exact >= RatingScale.PreciseMin;

    [RelayCommand]
    private void Cancel()
    {
        Result = null;
        Completed?.Invoke();
    }
}