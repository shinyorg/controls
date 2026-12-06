using AppKit;
using CoreGraphics;
using Foundation;
using Shiny.Maui.Controls.Desktop.TrayIcon;
using Shiny.Maui.Controls.Infrastructure;

namespace Shiny.Maui.Controls.Desktop.Walkthrough;

/// <summary>
/// AppKit backing for the desktop walkthrough: a borderless, transparent window over a whole display at
/// screen-saver level (above the notch's status level and the menu bar), and where views are on screen.
/// </summary>
/// <remarks>
/// <para>
/// Screen coordinates here are points with the origin at the top-left of the main display, which is
/// AppKit's bottom-left-origin space flipped against the main display's height.
/// </para>
/// <para>
/// Click-through is decided by where the pointer is, not by pixel alpha: a layer-backed content view
/// can't be relied on to report its transparent pixels as transparent to the window server, so a 60 Hz
/// check of the pointer flips <c>IgnoresMouseEvents</c> as it crosses into or out of the hole and the card.
/// </para>
/// <para>
/// The window stays borderless, so it never becomes key. Keys come through a local monitor, which sees
/// every key the app is sent once it's active, whichever of its windows has focus (or none does).
/// </para>
/// </remarks>
static class WalkthroughPlatform
{
    const ushort KeyReturn = 36;
    const ushort KeyEscape = 53;
    const ushort KeyKeypadEnter = 76;
    const ushort KeyArrowLeft = 123;
    const ushort KeyArrowRight = 124;

    sealed class InputState
    {
        public WalkthroughScreen Display = null!;
        public Rect Hole;
        public bool PassThrough;
        public bool BlockBackdrop;
        public Rect Callout;
        public NSTimer? Timer;
    }

    static readonly Dictionary<IntPtr, InputState> Inputs = new();


    public static bool IsSupported => true;

    public static IWalkthroughOverlay CreateOverlay() => new MauiWalkthroughOverlay();


    // ---------------------------------------------------------------------------------------------
    // Where things are
    // ---------------------------------------------------------------------------------------------

    static NSScreen MainScreen() => NSScreen.Screens.FirstOrDefault() ?? NSScreen.MainScreen!;

    static double MainHeight() => MainScreen().Frame.Height;

    static WalkthroughScreen DisplayOf(NSScreen screen)
    {
        var frame = screen.Frame;
        var top = MainHeight() - (frame.Y + frame.Height);
        var key = screen.DeviceDescription["NSScreenNumber"]?.ToString() ?? screen.LocalizedName;
        return new WalkthroughScreen(key, new Rect(frame.X, top, frame.Width, frame.Height), new Size(frame.Width, frame.Height), 1);
    }

    static WalkthroughScreen DisplayAt(Point screenPoint)
    {
        var displays = NSScreen.Screens.Select(DisplayOf).ToList();
        return displays.FirstOrDefault(d => d.Bounds.Contains(screenPoint)) ?? DisplayOf(MainScreen());
    }

    public static WalkthroughScreen PrimaryDisplay() => MacMainThread.Invoke(() => DisplayOf(MainScreen()));

    public static WalkthroughSpot? Locate(VisualElement element) => MacMainThread.Invoke(() =>
    {
        if (element.Window is not { } window || window.Page is not { } page)
            return null;
        if (window.Handler?.PlatformView is not NSWindow native || !native.IsVisible || native.ContentView is not { } content)
            return null;
        if (ViewGeometry.BoundsIn(element, page) is not { } local)
            return null;

        var frame = native.ConvertRectToScreen(content.Frame);
        var top = MainHeight() - (frame.Y + frame.Height);
        var screen = new Rect(frame.X + local.X, top + local.Y, local.Width, local.Height);
        var display = DisplayAt(screen.Center);
        return (WalkthroughSpot?)new WalkthroughSpot(display, display.ToLocal(screen));
    });

    public static WalkthroughSpot? LocateScreen(Rect screen) => MacMainThread.Invoke(() =>
    {
        var display = DisplayAt(screen.Center);
        return (WalkthroughSpot?)new WalkthroughSpot(display, display.ToLocal(screen));
    });


    // ---------------------------------------------------------------------------------------------
    // Focus
    // ---------------------------------------------------------------------------------------------

    public static object? CaptureFocus() => MacMainThread.Invoke(() =>
    {
        var front = NSWorkspace.SharedWorkspace.FrontmostApplication;
        return front is not null && front.ProcessIdentifier != NSRunningApplication.CurrentApplication.ProcessIdentifier ? front : null;
    });

    public static void RestoreFocus(object? token)
    {
        if (token is not NSRunningApplication app)
            return;
        MacMainThread.Invoke(() => app.Activate(NSApplicationActivationOptions.ActivateIgnoringOtherWindows));
    }


    // ---------------------------------------------------------------------------------------------
    // The overlay window
    // ---------------------------------------------------------------------------------------------

    public static void InitializeOverlay(object platformWindow)
    {
        if (platformWindow is not NSWindow window)
            return;

        MacMainThread.Invoke(() =>
        {
            window.StyleMask = NSWindowStyle.Borderless;
            window.IsOpaque = false;
            window.BackgroundColor = NSColor.Clear;
            window.HasShadow = false;
            window.IgnoresMouseEvents = false;
            // Above the notch (status level) and the menu bar it sits in.
            window.Level = NSWindowLevel.ScreenSaver;
            window.HidesOnDeactivate = false;
            window.SetExcludedFromWindowsMenu(true);
            window.CollectionBehavior =
                NSWindowCollectionBehavior.CanJoinAllSpaces |
                NSWindowCollectionBehavior.FullScreenAuxiliary |
                NSWindowCollectionBehavior.Stationary |
                NSWindowCollectionBehavior.IgnoresCycle;

            if (window.ContentView is { } content)
            {
                content.WantsLayer = true;
                if (content.Layer != null)
                    content.Layer.BackgroundColor = NSColor.Clear.CGColor;
            }

            window.AlphaValue = 0f;
            window.OrderOut(null);
        });
    }

    public static void ShowOverlay(object platformWindow, WalkthroughScreen display, bool takeFocus)
    {
        if (platformWindow is not NSWindow window)
            return;

        MacMainThread.Invoke(() =>
        {
            var y = MainHeight() - (display.Bounds.Y + display.Bounds.Height);
            window.SetFrame(new CGRect(display.Bounds.X, y, display.Bounds.Width, display.Bounds.Height), true);
            window.AlphaValue = 1f;
            if (takeFocus)
                NSApplication.SharedApplication.ActivateIgnoringOtherApps(true);
            window.OrderFrontRegardless();

            if (Inputs.TryGetValue(window.Handle, out var state))
                state.Display = display;
        });
    }

    public static void SetOverlayInput(object platformWindow, WalkthroughScreen display, Rect hole, bool passThrough, bool blockBackdrop, Rect callout)
    {
        if (platformWindow is not NSWindow window)
            return;

        MacMainThread.Invoke(() =>
        {
            if (!Inputs.TryGetValue(window.Handle, out var state))
            {
                state = new InputState();
                Inputs[window.Handle] = state;
                state.Timer = NSTimer.CreateRepeatingScheduledTimer(1d / 60d, _ => Track(window, state));
            }

            state.Display = display;
            state.Hole = hole;
            state.PassThrough = passThrough;
            state.BlockBackdrop = blockBackdrop;
            state.Callout = callout;
            Track(window, state);
        });
    }

    /// <summary>Takes clicks where the pointer is over the card or a blocking dim; lets them through elsewhere.</summary>
    static void Track(NSWindow window, InputState state)
    {
        var mouse = NSEvent.CurrentMouseLocation;
        var point = new Point(mouse.X - state.Display.Bounds.X, MainHeight() - mouse.Y - state.Display.Bounds.Y);

        var accept = state.Callout.Contains(point)
            || (state.BlockBackdrop && !(state.PassThrough && state.Hole.Contains(point)));

        if (window.IgnoresMouseEvents == accept)
            window.IgnoresMouseEvents = !accept;
    }

    public static void CloseOverlay(object platformWindow)
    {
        if (platformWindow is not NSWindow window)
            return;

        MacMainThread.Invoke(() =>
        {
            if (Inputs.Remove(window.Handle, out var state))
                state.Timer?.Invalidate();
            window.AlphaValue = 0f;
            window.OrderOut(null);
        });
    }


    // ---------------------------------------------------------------------------------------------
    // Keys
    // ---------------------------------------------------------------------------------------------

    public static IDisposable WatchKeys(object platformWindow, Action<WalkthroughKey> pressed)
    {
        NSObject? monitor = null;
        MacMainThread.Invoke(() =>
        {
            // Local: only keys already sent to this app, so no accessibility permission is needed.
            monitor = NSEvent.AddLocalMonitorForEventsMatchingMask(NSEventMask.KeyDown, ev =>
            {
                // Typing into a field (a step that lets the user use a text box) keeps its arrows and Return.
                if (ev.Window?.FirstResponder is NSText)
                    return ev;

                WalkthroughKey? key = ev.KeyCode switch
                {
                    KeyEscape => WalkthroughKey.Skip,
                    KeyReturn or KeyKeypadEnter or KeyArrowRight => WalkthroughKey.Next,
                    KeyArrowLeft => WalkthroughKey.Back,
                    _ => null
                };
                if (key is null)
                    return ev;

                pressed(key.Value);
                return null!;
            });
        });

        return new Disposer(() => MacMainThread.Invoke(() =>
        {
            if (monitor is not null)
                NSEvent.RemoveMonitor(monitor);
        }));
    }


    sealed class Disposer(Action dispose) : IDisposable
    {
        Action? action = dispose;

        public void Dispose()
        {
            this.action?.Invoke();
            this.action = null;
        }
    }
}
