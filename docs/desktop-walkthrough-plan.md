# Desktop walkthrough — a guided tour across windows and the whole screen

A walkthrough for desktop apps whose UI isn't one page in one window: a notch, a tray icon, a settings
window, a quick-entry bar. Dim the display, cut a spotlight around a control in *any* of the app's windows
(or around a rectangle that isn't a view at all, like a menu-bar icon), and put the callout beside it, over
the desktop if that's where there's room.

**Status:** built (all phases). The control is documented in [controls/desktop-walkthrough.md](controls/desktop-walkthrough.md). Differences from this plan: taps on the target use the target's own Clicked/tap (clicks reach it through the hole) instead of global mouse hooks; targets are followed by re-measuring every 80 ms instead of window-move notifications; macOS click-through toggles `IgnoresMouseEvents` from the pointer position instead of relying on pixel alpha; there is no `ITrayIcon.ScreenBounds` yet (use `ScreenTarget`).
**Applies to:** `Shiny.Maui.Controls.Desktop` (new `DesktopWalkthrough`), with a refactor in
`Shiny.Maui.Controls` so both walkthroughs share one engine and one callout. macOS AppKit, Windows and
Linux heads. The mobile `Walkthrough` keeps its API and behaviour.
**First consumer:** Notcho (first-run tour, what's new per release, per-chip tours). See Notcho's
`docs/plans/tours.md`.

## Why a separate control

`Walkthrough` paints into `PageOverlay`'s layer inside one page's content. That's right for a phone and wrong
for a desktop app built from small windows:

| | `Walkthrough` (MAUI) | What a desktop tour needs |
|---|---|---|
| Where it draws | Inside `page.Content` | Above every window on the display, including the desktop |
| Targets | `VisualElement` in the same page | Views in any of the app's windows, or a screen rectangle (tray icon, camera notch) |
| Target lifetime | Fixed: `{x:Reference}` checked at compile time | Rebuilt often: a notch panel rebuilds its tab when data changes, so a reference goes stale |
| Before a step | Scroll it into view | Open the panel, switch the tab, show the window, wait for the morph to finish |
| Advancing | Next, tap the target, timer | Also "when something happens" (the panel opened, a setting changed) |
| Keyboard | None on MAUI | Arrows, Enter, Escape, but the notch window never takes focus |
| Moving targets | Measured once per step | The notch window animates its frame while opening; follow it |

The notch window is the sharpest case. It's borderless, sized to its content and never key. A tour drawn
inside it is clipped to the notch's shape, so the dim stops at the notch and the callout can't hang below
it. Adding all this to `Walkthrough` would put window, screen and Win32 code into the core package's design
for one host family. So it's a new control in the Desktop package, sharing the parts that don't care where
they draw.

## What's shared, what's new

### Shared (refactored out of `Walkthrough`, internal, `InternalsVisibleTo` already covers Desktop)

- **`WalkthroughStep`** and its properties (Title, Text, Display, Highlight, Placement, AnimationIn,
  Duration, AllowTargetInteraction, IsVisible, Name, Content, ContentTemplate). Not sealed;
  `DesktopWalkthroughStep` derives from it.
- **The enums** (`WalkthroughDisplay`, `WalkthroughAnimation`, `WalkthroughHighlight`,
  `WalkthroughEndReason`) and the event args.
- **`IWalkthroughStore`** and `RememberRunKey` semantics.
- **The run engine.** `Walkthrough.cs` mixes the state machine (Start/Next/Back/Skip/Stop/GoTo, the
  signal queue, "a Stop while starting ends as Stopped", "a Start while tearing down is queued", visible-step
  numbering, timers) with the drawing. Pull the state machine into an internal `WalkthroughRunner` that
  talks to an `IWalkthroughSurface` (show step, move hole, hide). `Walkthrough` becomes runner + page
  surface, and its tests keep passing unchanged. That's the gate for this phase.
- **The callout.** `Walkthrough.Chrome.cs` builds the card, tail, counter and nav row inline. Pull it into
  an internal `WalkthroughCallout` view with the same automation ids, so the desktop surface puts the same
  card in its overlay window and themes apply to both.

### New in `Shiny.Maui.Controls.Desktop`

```csharp
public sealed class DesktopWalkthrough        // not a View: it isn't on any one page
{
    public IList<DesktopWalkthroughStep> Steps { get; }
    public string? RememberRunKey { get; set; }
    public double OverlayOpacity { get; set; } = 0.6;
    public bool DimAllDisplays { get; set; }      // default: only the display the step is on
    public bool KeyboardNavigation { get; set; } = true;

    public event EventHandler? Started;
    public event EventHandler<WalkthroughStepEventArgs>? StepChanged;
    public event EventHandler<WalkthroughEndedEventArgs>? Ended;

    public Task<WalkthroughEndReason> RunAsync(CancellationToken ct = default); // completes when it ends
    public void Next(); public void Back(); public void Skip(); public void Stop();
    public void GoTo(string name);
    public bool HasRun { get; }  public void Reset();
}

public class DesktopWalkthroughStep : WalkthroughStep
{
    // Targets: one of these, resolved when the step starts and again whenever it's re-measured.
    public Func<VisualElement?>? TargetResolver { get; set; }   // live element, any window
    public Func<Rect?>? ScreenTarget { get; set; }              // screen points, for things that aren't views

    // Hooks.
    public Func<CancellationToken, Task>? PrepareAsync { get; set; } // open the panel, switch tab
    public Func<CancellationToken, Task>? AdvanceWhen { get; set; }  // completes -> Next
    public Func<Task>? LeaveAsync { get; set; }                      // undo Prepare if needed
}
```

`Target` (inherited) still works for a view that outlives the tour. `TargetResolver` is the normal desktop
case, because the element that's there when step 4 starts isn't the one that was there at launch.

`services.AddDesktopWalkthrough()` registers the surface for the head. `IDesktopWalkthroughPresenter` is the
platform seam, like `IScreenGlowPresenter`.

## The overlay

One transparent, borderless window per display that takes part (the step's display, or all of them with
`DimAllDisplays`), above the app's own windows, including the notch (`NSWindowLevel.Status` on macOS,
`HWND_TOPMOST` on Windows). It draws the dim with the spotlight hole and the highlight ring. Everything is
in **screen points**; the overlay window's origin is its display's origin.

### Click-through in the hole

`AllowTargetInteraction` and `AdvanceOnTargetTap` need clicks in the hole to reach the window underneath.
The core control fences the hole with four panels because one MAUI hit-test surface has no notion of a hole.
Here it's done by the OS:

| Head | Hole | Rest of the dim |
|---|---|---|
| macOS | Fully transparent pixels of a non-opaque borderless window are click-through. **Verify first**; fallback is toggling `IgnoresMouseEvents` from a local + global mouse-moved monitor as the pointer crosses the hole edge | Swallows clicks (a click on the dim does nothing, or Next if `AdvanceOnBackdropTap`) |
| Windows | Pixels with alpha 0 in an `UpdateLayeredWindow` bitmap are hit-test transparent by the OS | Alpha > 0 swallows clicks |
| Linux X11 | Input shape (`XShapeCombineRectangles`, `ShapeInput`) minus the hole | Inside the input shape |
| Linux Wayland | `gdk_surface_set_input_region` minus the hole, but the compositor places the window. Fullscreen it on the target output; document that placement and stacking are the compositor's | as X11 |

A tap in the hole when `AdvanceOnTargetTap` is set: a click-through window can't see the click, so the
surface watches for it (a global mouse-down monitor on macOS, `WH_MOUSE_LL` scoped to the tour on Windows,
an X11 `XInput2` raw button event) and advances when it lands in the hole. Where none is available, fall
back to `AdvanceWhen`.

### The callout

- **macOS and Linux:** in the overlay window itself. It's a MAUI page, so `WalkthroughCallout` goes in as
  is, placed with the core control's placement code against the hole in screen points.
- **Windows:** WinUI has no per-pixel alpha (why `WindowsScreenGlow` renders GDI+ into layered windows).
  The dim, hole, ring **and the callout's tail** go into the layered bitmap. The card itself is a small
  separate WinUI window (no frame, DWM rounded corners, `WS_EX_TOOLWINDOW`, topmost above the dim)
  hosting `WalkthroughCallout` without its tail, placed where the core control would put the card. That
  keeps one look across heads and one card implementation.
- Placement prefers the side of the target with room **on the same display**, and never across a
  display edge. For the notch that's almost always below.

Bitmap cost on Windows: the dim is full-screen, so a 1440p frame is about 15 MB through
`UpdateLayeredWindow`. Unlike the glow, the dim doesn't animate every frame: draw it when the hole
moves, and animate the hole's move at a reduced frame budget (target 30 fps, measure). If that's still
too slow on 4K, split into the four bands around the hole plus a small window for the ring, as the glow
does.

### Keyboard

The notch never takes focus, and a borderless `NSWindow` can't become key. While the tour runs, the
**callout** is the key surface: on macOS the overlay window is a `canBecomeKey` subclass
created by the presenter (not MAUI's default window class) and the app is activated for the tour's
duration. On Windows the card window takes focus. On Linux the overlay takes focus. Keys come through the
existing `KeyboardShortcutPlatform` attach: Right/Enter = Next, Left = Back, Escape = Skip. The app the user
was in gets focus back when the tour ends (macOS: remember `NSWorkspace.FrontmostApplication` and
re-activate it).

## Measuring targets in screen points

New internal `ScreenGeometry.BoundsOnScreen(VisualElement)`: the element's bounds in its MAUI `Window`
(the core control's `ViewGeometry.BoundsIn`, which already subtracts scroll offsets) plus the platform
window's content origin on screen:

| Head | Window content origin |
|---|---|
| macOS | `NSWindow.ConvertRectToScreen(contentView.frame)`, flipped from AppKit's bottom-left origin against the window's `NSScreen` |
| Windows | `ClientToScreen` on the HWND, divided by the window's DPI scale (`GetDpiForWindow / 96`) |
| Linux X11 | `XTranslateCoordinates` to the root window |
| Linux Wayland | Not available to clients. Steps there use views in the overlay's own output only, or `ScreenTarget`. Document it |

`ScreenTarget` covers what isn't a view. The Desktop package exposes the two its own services know:
`ITrayIcon.ScreenBounds` (the status item button frame on macOS, `Shell_NotifyIconGetRect` on Windows,
null on Linux where the tray host doesn't say) and `INotchWindowService.HardwareNotchFrame` on screen.

### Following a target

A step re-measures:

- **when it starts**, after `PrepareAsync`, settling by measurement (poll each frame until two samples
  match, capped at ~600 ms), the same approach as `walkthrough-viewport-plan.md` A4;
- **when the target's window moves or resizes** (`NSWindow` frame notifications, `WM_WINDOWPOSCHANGED`,
  GTK `notify::default-width/height`), which is how it follows the notch's open morph;
- **when the target's size changes** (`SizeChanged`).

The hole animates to the new rect (the core control's spotlight move animation).

A resolver that returns null, or a rect not on any display, makes the step **targetless** (centred card, no
hole), plus a `Debug.WriteLine` naming the step. Same rule as viewport plan A5.

## Hooks and ordering

Per step: `PrepareAsync` (cancellable, with a ceiling, default 3 s), then resolve and measure, then show.
`AdvanceWhen` runs alongside the user's Next/Back/Skip; whichever comes first wins and the rest are
cancelled. `LeaveAsync` runs when leaving the step in any direction. Back re-runs the previous step's
`PrepareAsync`, so hooks must be idempotent ("open the tray tab", not "toggle the panel").

## Accessibility

- Each step's title and text are announced (`SemanticScreenReader.Announce`) when it shows.
- The card's buttons are reachable by Tab with the keyboard surface focused.
- Reduced motion (`NSWorkspace.AccessibilityDisplayShouldReduceMotion`, `SPI_GETCLIENTAREAANIMATION`,
  GTK `gtk-enable-animations`) swaps animations for fades and skips the hole's travel.

## Phases

1. **Core refactor.** `WalkthroughRunner` + `IWalkthroughSurface`, `WalkthroughCallout`. No behaviour
   change; `WalkthroughTests` pass unchanged; one new test pinning the runner on a fake surface.
2. **macOS.** `ScreenGeometry`, the overlay window, click-through check (and the fallback if needed), the
   keyboard surface, `DesktopWalkthrough`, a sample tour in the sample app across the notch, a regular
   window and the tray icon.
3. **Linux.** X11 input shape and coordinates; Wayland as documented limits.
4. **Windows.** Layered dim with the tail, card window, click-through by alpha, `WH_MOUSE_LL` scoped to
   target taps, DPI.
5. **Docs.** `docs/controls/desktop-walkthrough.md`, the skill (`SKILLS/shiny-controls`), release notes.

Phase 2 is enough for Notcho to start on macOS while 3 and 4 follow.

## Open questions

- **macOS click-through by alpha.** If MAUI's AppKit head backs the content view with a layer that
  reports itself opaque, transparent pixels won't pass clicks. The fallback costs a mouse monitor. Prove
  it in phase 2 before building on it.
- **Activating the app for keys.** Taking focus from the user's app is right for a first-run tour they
  started. It's wrong for a "what's new" tour that appears by itself. Option: start with no focus and
  mouse-only navigation, and take focus on the first click on the card. Decide during phase 2.
- **Multiple displays.** Dimming only the step's display is the default. A step whose target moves to
  another display (the notch is on several) follows the resolver, which the app points at the notch it
  means.
