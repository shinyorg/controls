#if !ANDROID && !IOS && !MACCATALYST
namespace Shiny.Maui.Controls.Desktop.Walkthrough;

/// <summary>A display, as the overlay sees it.</summary>
/// <param name="Key">The platform's name for it, stable for the run.</param>
/// <param name="Bounds">Where it is in the platform's screen coordinates (points on macOS, pixels on Windows and Linux).</param>
/// <param name="Size">Its size in the points everything on it is laid out in.</param>
/// <param name="Scale">Screen coordinates per point: 1 on macOS, the monitor's DPI scale on Windows.</param>
sealed record WalkthroughScreen(string Key, Rect Bounds, Size Size, double Scale)
{
    /// <summary>A rect in screen coordinates as points on this display.</summary>
    public Rect ToLocal(Rect screen) => new(
        (screen.X - this.Bounds.X) / this.Scale,
        (screen.Y - this.Bounds.Y) / this.Scale,
        screen.Width / this.Scale,
        screen.Height / this.Scale
    );

    public bool Contains(Rect screen) => this.Bounds.Contains(screen.Center);
}


/// <summary>Where a target is: which display, and where on it in points.</summary>
sealed record WalkthroughSpot(WalkthroughScreen Display, Rect Rect);


enum WalkthroughKey
{
    Next,
    Back,
    Skip
}


/// <summary>How the dim is drawn, from the walkthrough's settings.</summary>
sealed record WalkthroughScrimStyle(Color? OverlayColor, double OverlayOpacity, Color? RingColor, double RingThickness);


/// <summary>
/// What a desktop walkthrough draws in: the dim with its hole, and the callout card, on one display at a
/// time, above every window. One per run.
/// </summary>
/// <remarks>
/// A transparent MAUI window on macOS and Linux; on Windows, where a WinUI window can't be see-through, a
/// layered window for the dim and a small window for the card.
/// </remarks>
interface IWalkthroughOverlay
{
    /// <summary>The overlay window's title, which a screen reader or window switcher may show. Set before <see cref="OpenAsync"/>.</summary>
    string WindowTitle { get; set; }

    /// <summary>Builds the windows, hidden. False when they couldn't be made.</summary>
    Task<bool> OpenAsync(WalkthroughCallout callout, WalkthroughScrimStyle style, Action backdropTapped, Action<WalkthroughKey> keyPressed);

    /// <summary>The display it's on, once shown.</summary>
    WalkthroughScreen? Display { get; }

    /// <summary>Shows it on a display, moving it there if it was on another.</summary>
    Task ShowOnAsync(WalkthroughScreen display, bool takeFocus);

    /// <summary>The dim's strength, 0 to 1, for fading in and out.</summary>
    double BackdropOpacity { get; set; }

    /// <summary>Whether there is a dim at all this run.</summary>
    bool BackdropVisible { get; set; }

    /// <summary>The cut-out, in points on the display.</summary>
    Rect Hole { get; set; }

    void SetHoleShape(WalkthroughHighlight shape, double cornerRadius);

    /// <summary>
    /// What clicks reach: the hole passes them to the window underneath when <paramref name="passThrough"/>;
    /// the dim takes them when <paramref name="blockBackdrop"/>; the card always does.
    /// </summary>
    void SetInput(Rect hole, bool passThrough, bool blockBackdrop, Rect callout);

    /// <summary>Whether the card can draw its tail here. Not on Windows, where the card is its own window.</summary>
    bool SupportsTail { get; }

    /// <summary>Lets the card take its size for the step's content.</summary>
    Task SettleCalloutAsync();

    /// <summary>Puts the card at a rect, in points on the display.</summary>
    void PlaceCallout(Rect bounds);

    /// <summary>Takes everything off the screen and lets the windows go.</summary>
    void Close();
}
#endif
