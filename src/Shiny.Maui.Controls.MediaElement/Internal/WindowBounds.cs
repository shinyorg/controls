namespace Shiny.Maui.Controls.Media.Internal;

/// <summary>Where a view sits in its window, for anchoring a system flyout to it.</summary>
static class WindowBounds
{
    /// <summary>
    /// The view's rectangle in window coordinates, or <see cref="Rect.Zero"/> where that isn't needed or isn't known.
    /// Only Windows uses it: its cast picker is a flyout that has to be told where to point.
    /// </summary>
    public static Rect Of(VisualElement view)
    {
#if WINDOWS
        if (view.Handler?.PlatformView is not Microsoft.UI.Xaml.FrameworkElement element || element.XamlRoot is null)
            return Rect.Zero;

        try
        {
            // In XAML units (DIPs) relative to the window's content, which is what the UWP-era pickers were given.
            var bounds = element.TransformToVisual(null).TransformBounds(
                new Windows.Foundation.Rect(0, 0, element.ActualWidth, element.ActualHeight));

            return new Rect(bounds.X, bounds.Y, bounds.Width, bounds.Height);
        }
        catch (Exception)
        {
            // not in the visual tree yet
            return Rect.Zero;
        }
#else
        return Rect.Zero;
#endif
    }
}
