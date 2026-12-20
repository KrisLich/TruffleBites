using System.Windows;
using System.Windows.Media;

namespace TruffleBites.UI.Shared;

public static class VisualTree
{
    public static T? FindAncestor<T>(DependencyObject? element) where T : DependencyObject
    {
        while (element is not null)
        {
            if (element is T match)
                return match;

            // A popup (like an open dropdown) has its own visual tree, so when the visual
            // parent runs out we carry on through the logical tree.
            // Text runs aren't visuals at all and use the logical tree too.
            var parent = element is Visual or System.Windows.Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(element)
                : null;

            element = parent ?? LogicalTreeHelper.GetParent(element);
        }
        return null;
    }
}