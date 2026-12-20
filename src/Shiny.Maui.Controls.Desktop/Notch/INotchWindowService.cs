#if !ANDROID && !IOS && !MACCATALYST
namespace Shiny.Maui.Controls.Desktop.Notch;

/// <summary>
/// Puts a <see cref="NotchView"/> at the top-centre of the screen, in a borderless window above every
/// other application, and morphs it to fit whatever content you give it. On a MacBook it lives in the
/// camera notch and grows out of it.
/// </summary>
/// <remarks>
/// <para>
/// On a Mac whose display has a notch, the empty notch is exactly the size of the hardware cut-out, so
/// it disappears into it; give it content and it extends down out of the notch. Everywhere else — a Mac
/// display without one, Windows, Linux — it is a floating island centred at the top of the screen.
/// </para>
/// <para>
/// macOS AppKit (<c>net11.0-macos</c>), Windows and Linux (GTK4, the <c>net11.0</c> asset) only. The
/// type does not exist on Android, iOS or Mac Catalyst, so shared code guards it with
/// <c>#if !ANDROID &amp;&amp; !IOS &amp;&amp; !MACCATALYST</c>; put an in-app <see cref="NotchView"/> on the page
/// there instead. Under a Linux Wayland session the compositor decides where the window goes and how
/// it stacks.
/// </para>
/// <para>
/// The window never takes keyboard focus, so the content is for glancing and clicking — status, media
/// controls, a timer, a progress readout — not for typing.
/// </para>
/// </remarks>
public interface INotchWindowService : IDisposable
{
    /// <summary>
    /// The <see cref="NotchDisplay.Id"/> of the display this notch is on, or null for the primary display
    /// (see <see cref="INotchWindowFactory"/>).
    /// </summary>
    string? DisplayId { get; }

    /// <summary>The notch's own window once it has been shown; null before. Tells a notch window's events from the app's other windows.</summary>
    Window? Window { get; }

    /// <summary>True when the display the notch is shown on has a camera notch. Only ever true on macOS.</summary>
    bool HasHardwareNotch { get; }

    /// <summary>
    /// The camera cut-out, in points (<see cref="Size.Zero"/> without one). Content that should sit
    /// <em>beside</em> the camera rather than below it — a "live activity" peeking out either side — lays
    /// itself out around this width at this height.
    /// </summary>
    Size HardwareNotchSize { get; }

    /// <summary>
    /// Where along the top of its display the notch sits, as the fraction of the display's width at its
    /// centre: 0.5 (the default) is centred. Near an edge the notch is kept on screen. Ignored on a display
    /// with a camera notch, where the notch always hugs the camera. Setting it moves the notch straight away.
    /// </summary>
    double HorizontalPosition { get; set; }

    /// <summary>
    /// Puts the window's top left corner here instead of at the top of the display, in points from the display's
    /// own top left corner: a panel that drops down under something other than the notch. Null (the default) is
    /// the notch's usual place. It works the same on a display with a camera notch, which the window then leaves
    /// alone: it takes no shape or room from the cut-out, and it can't be dragged. Kept on the display sideways.
    /// It unrolls from its top edge as it shows, so it seems to come out of what it's under (see also
    /// <see cref="HideAsync"/>). Setting this while the window is on screen moves it there; set it before the content, whose shape
    /// depends on it.
    /// </summary>
    Point? Anchor { get; set; }

    /// <summary>
    /// Where the window is, or is morphing to, in points from its display's top left corner: what to work an
    /// <see cref="Anchor"/> for another notch window out from. <see cref="Rect.Zero"/> while it isn't shown.
    /// Under a Linux Wayland session it is where the window was asked to go.
    /// </summary>
    Rect Frame { get; }

    /// <summary>The size of the display the notch is on, in points, the menu bar and taskbar included.</summary>
    Size DisplaySize { get; }

    /// <summary>
    /// Pressing on the notch and dragging slides it along the top of its display, changing
    /// <see cref="HorizontalPosition"/>. Off by default, and never on a display with a camera notch. A drag
    /// doesn't count as a click, so it raises no <see cref="Tapped"/>. Not under a Linux Wayland session,
    /// where the compositor places the window.
    /// </summary>
    bool IsDraggable { get; set; }

    /// <summary>A drag is moving the notch right now.</summary>
    bool IsDragging { get; }

    /// <summary>A drag began moving the notch: the pointer went down on it and moved past a few points.</summary>
    event EventHandler? DragStarted;

    /// <summary>A drag ended, with the notch at its new <see cref="HorizontalPosition"/>, which is the time to save it.</summary>
    event EventHandler? DragCompleted;

    /// <summary>Whether the mouse pointer is over the notch window right now.</summary>
    bool IsPointerOver { get; }

    /// <summary>
    /// The pointer moved onto the notch, whether or not your app is active, so a notch that expands on
    /// hover can be built on it. No accessibility permission is needed on any platform.
    /// </summary>
    event EventHandler? PointerEntered;

    /// <summary>The pointer left the notch (or the notch was hidden while the pointer was over it).</summary>
    event EventHandler? PointerExited;

    /// <summary>Whether the notch window is on screen.</summary>
    bool IsVisible { get; }

    /// <summary>The content currently in the notch.</summary>
    View? Content { get; }

    /// <summary>Raised when the notch surface (not a button inside the content) is clicked.</summary>
    event EventHandler? Tapped;

    /// <summary>Shows the notch, optionally with new content. Showing with no content shows the empty notch.</summary>
    /// <param name="content">The content, or null to keep what is there.</param>
    /// <param name="configure">Styles the notch for this content only. See <see cref="SetContentAsync"/>.</param>
    Task ShowAsync(View? content = null, Action<NotchView>? configure = null);

    /// <summary>
    /// Replaces the content and morphs to fit it. Content that only changes its own size needs no call —
    /// the notch follows it.
    /// </summary>
    /// <param name="content">The new content, or null for the empty notch.</param>
    /// <param name="configure">
    /// Styles the notch for this content only — padding, minimum height, shape — after the service's own
    /// geometry and <see cref="NotchWindowOptions.Configure"/>, so it wins. Each content gets a fresh
    /// notch, so nothing set here carries over to the next.
    /// </param>
    Task SetContentAsync(View? content, Action<NotchView>? configure = null);

    /// <summary>
    /// Whether the window morphs as its content changes size by itself (true, the default) or takes the new size at
    /// once. Turn it off around a change that only adds room beside what's drawn, which would drift while it morphed.
    /// New content always morphs.
    /// </summary>
    bool AnimatesResize { get; set; }

    /// <summary>Takes the notch off screen. The window is kept, so the next show is instant.</summary>
    void Hide();

    /// <summary>
    /// Takes the notch off screen, an anchored one (see <see cref="Anchor"/>) by rolling it back up to its top edge
    /// first. Completes once it's hidden, or once it's shown again on the way, when it stays.
    /// </summary>
    Task HideAsync();
}
#endif
