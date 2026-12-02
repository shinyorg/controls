namespace Shiny.Blazor.Controls;

/// <summary>How a <see cref="ShinyTabBar"/> leaves the screen and comes back when <see cref="ShinyTabBar.IsVisible"/> changes.</summary>
public enum TabBarHideAnimation
{
    /// <summary>Slides off its docked edge and back. The default.</summary>
    Slide,

    /// <summary>Fades out in place and back in.</summary>
    Fade,

    /// <summary>Disappears and reappears with no animation.</summary>
    None
}


/// <summary>What a <see cref="ShinyTabBar"/> does while the page under it scrolls.</summary>
/// <remarks>
/// Scrolling down past <see cref="ShinyTabBar.ScrollThreshold"/> hides the bar; scrolling back up by
/// the same distance, or reaching the top, brings it back. The scroll never writes
/// <see cref="ShinyTabBar.IsVisible"/>, so a bar the page hid on purpose stays hidden.
/// </remarks>
public enum TabBarScrollBehavior
{
    /// <summary>The bar stays put. The default.</summary>
    None,

    /// <summary>Slides away while scrolling down and slides back while scrolling up.</summary>
    Slide,

    /// <summary>Fades out while scrolling down and fades back in while scrolling up.</summary>
    Fade
}
