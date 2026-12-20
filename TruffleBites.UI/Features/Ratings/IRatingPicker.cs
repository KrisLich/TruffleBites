namespace TruffleBites.UI.Features.Ratings;

public interface IRatingPicker
{
    /// <summary>Shows the knob. Returns the chosen rating, or null if the user cancelled.</summary>
    double? Pick(string movieTitle, double? current);
}