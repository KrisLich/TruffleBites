using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace TruffleBites.UI.Shared;

public static class ScrollWheel
{
    /// <summary>Use from a ScrollViewer's PreviewMouseWheel so the wheel works over any child.</summary>
    public static void Forward(object sender, MouseWheelEventArgs e)
    {
        var scroll = (ScrollViewer)sender;
        // An open dropdown (like the rating list) must scroll its own items, not the page.
        if (VisualTree.FindAncestor<ComboBox>(e.OriginalSource as DependencyObject) is { IsDropDownOpen: true })
            return;
        e.Handled = true;

        if (scroll.ScrollableHeight > 0)
        {
            scroll.ScrollToVerticalOffset(scroll.VerticalOffset - e.Delta);
            return;
        }

        // Nothing to scroll in here, so hand the wheel to whatever hosts the page.
        var forwarded = new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta)
        {
            RoutedEvent = UIElement.MouseWheelEvent,
            Source = sender
        };
        (scroll.Parent as UIElement)?.RaiseEvent(forwarded);
    }
}