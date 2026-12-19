# Desktop Walkthrough

A guided tour of a desktop app across **all of its windows**: the display dims, a spotlight cuts around one thing at a time (in a borderless notch, a settings window, a tray popup, or a rectangle that isn't a view at all) and a card beside it says what it does, over the desktop if that's where there's room.

`Shiny.Maui.Controls.Desktop`. macOS (AppKit), Windows, and Linux under X11.

It's the desktop counterpart of [Walkthrough](walkthrough.md), which draws inside one page. That's right for a phone and wrong for a desktop app built from small windows: a tour drawn inside a content-sized notch window is clipped to the notch. This one draws in its own window above every other, so one tour can step from the notch into Settings and back. Both run the same engine and the same card, so Back, Skip, Stop, queued starts, the counter, the four displays and `RememberRunKey` behave the same.

```csharp
var tour = new DesktopWalkthrough
{
    RememberRunKey = "getting-started-v1",
    OverlayOpacity = 0.55,
    RingColor = Colors.DodgerBlue,
    RingThickness = 2
};

tour.Steps.Add(new DesktopWalkthroughStep { Title = "Welcome", Text = "A quick look around." });

tour.Steps.Add(new DesktopWalkthroughStep
{
    Title = "The notch",
    Text = "Move the pointer onto it to open it.",
    Placement = TooltipPlacement.Bottom,
    AllowTargetInteraction = true,
    // Found when the step starts: the notch's content is rebuilt as it changes.
    TargetResolver = () => notch.Content,
    // Moves on by itself once the user opens it.
    AdvanceWhen = async ct => { while (!panel.IsOpen) await Task.Delay(150, ct); }
});

tour.Steps.Add(new DesktopWalkthroughStep
{
    Text = "Settings lives here.",
    Highlight = WalkthroughHighlight.Circle,
    PrepareAsync = ct => { panel.Open(); return Task.CompletedTask; },
    TargetResolver = () => panel.SettingsButton
});

var how = await tour.RunAsync();   // Completed, Skipped or Stopped
```

It isn't a view: build it in code and call `RunAsync`, which completes when the tour ends however it ends.

## Steps

`DesktopWalkthroughStep` is a `WalkthroughStep` (title, text, custom content, display, highlight, placement, animations, `Duration`, `AllowTargetInteraction`, `AdvanceOnTargetTap`, `IsVisible`, `Name`) plus:

| Property | |
|---|---|
| `TargetResolver` | `Func<VisualElement?>`, asked when the step starts and again each time it's re-measured. Use it for anything that's rebuilt; `Target` still works for a view that outlives the tour. |
| `ScreenTarget` | `Func<Rect?>`: a rectangle that isn't a view (a tray icon, the camera notch), in screen coordinates: points with a top-left origin on macOS, physical pixels on Windows, GDK logical pixels on Linux. |
| `PrepareAsync` | Gets the app ready before the target is looked for: open a panel, switch a tab, show a window. Runs again on Back, so make it idempotent. Capped by `PrepareTimeout` (3 s); a failed prepare still shows the step. |
| `AdvanceWhen` | Completes when the step should move on by itself. Next, Back and Skip still work; whichever comes first wins. |
| `LeaveAsync` | Runs as the step is left, in any direction. |

A target that isn't on screen when the step starts, or whose resolver returns null, makes the step **targetless**: the card shows centred, and a `Debug.WriteLine` names the step. A tour never stalls on a missing view.

## Following the target

When a step starts it measures until two samples agree, so a window still opening (a notch morphing out) is pointed at where it lands. While the step shows, it re-measures every 80 ms and moves the spotlight and the card with the target, which covers windows that move or resize. The card is re-placed if its own size changes.

## The overlay

| | macOS | Windows | Linux (X11) |
|---|---|---|---|
| Dim and spotlight | Transparent borderless window at screen-saver level (above the notch and the menu bar) | GDI+ into a layered window (WinUI has no per-pixel alpha) | Undecorated transparent GTK window, kept above |
| Card | In the overlay window | Its own small borderless window, clipped to its corners; **no tail** | In the overlay window |
| Clicks through the hole | The window ignores the mouse while the pointer is over the hole, checked 60 times a second | Pixels at alpha 0 are left out of hit testing by the system; a blocking hole is painted at alpha 1 | Input region minus the hole |
| Keys | Local key monitor | The card window's key events | GTK key controller |

Only the display the step is on is dimmed. Under Wayland the compositor won't let a client place a window over other apps or say where its own windows are, so `DesktopWalkthrough.IsSupported` is false and `RunAsync` ends at once as `Stopped`.

## Keyboard and focus

Right or Enter moves on, Left goes back, Escape skips (`KeyboardNavigation`). Typing into a text field (a step with `AllowTargetInteraction` on an entry) keeps its own arrows and Return.

`TakeFocus` (on by default) brings the app forward when the tour starts and hands focus back to whatever had it when it ends. Turn it off for a tour that appears by itself, such as what's new after an update: it then takes focus only once its card is clicked.

## Remembering

`RememberRunKey` is recorded in `Walkthrough.Store`, the same `IWalkthroughStore` as the page walkthrough, when the tour completes (or is skipped, with `RememberOnSkip`). `HasRun` and `Reset()` read and clear it. `RunAsync` doesn't check it, so a "show me again" button just calls `RunAsync`; check `HasRun` before running a tour automatically.

## Settings

The same names and defaults as the page walkthrough: `UseOverlay`, `OverlayColor`, `OverlayOpacity` (0.6), `Highlight`, `HighlightPadding`, `HighlightCornerRadius`, `RingColor`, `RingThickness`, `SpotlightMoveDuration`, `ShowNavigation`, `ShowStepCounter`, `ShowSkip`, `ShowBack`, `NextText`/`BackText`/`SkipText`/`FinishText`, `StepCounterText` ("{0} of {1}"), `WindowTitle` (desktop only, "Walkthrough": the overlay window's title, which a screen reader or window switcher may show), `AdvanceOnBackdropTap`, `CalloutColor`, `CalloutTextColor`, `CalloutCornerRadius`, `MaxCalloutWidth`, `CalloutOffset`, `ScreenMargin`. Events: `Started`, `StepChanged`, `Ended`. Control: `Next()`, `Back()`, `Skip()`, `Stop()`, `GoTo(name)`.

## Code generation notes

- Namespace `Shiny.Maui.Controls.Desktop.Walkthrough`; guard with `#if !ANDROID && !IOS && !MACCATALYST` like the other desktop services.
- Build it in code, not XAML. Prefer `TargetResolver` over `Target` for anything inside a panel, tab or list that rebuilds.
- Check `DesktopWalkthrough.IsSupported` before offering a tour in UI; on Wayland it's false.
- Don't run a tour automatically without checking `HasRun` (or your own flag): `RunAsync` always runs.
- Use `TakeFocus = false` for tours that start by themselves.
