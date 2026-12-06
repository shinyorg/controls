using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Shiny.Maui.Controls.Desktop.Notch;
using Shiny.Maui.Controls.Infrastructure;
using Win32 = Shiny.Maui.Controls.Desktop.QuickEntry.QuickEntryInterop;
using WinUIWindow = Microsoft.UI.Xaml.Window;

namespace Shiny.Maui.Controls.Desktop.Walkthrough;

/// <summary>
/// Win32 backing for the desktop walkthrough: where views are on screen, which monitor they're on, and
/// who had focus. The overlay itself is <see cref="WindowsWalkthroughOverlay"/>.
/// </summary>
/// <remarks>
/// Screen coordinates are physical pixels, as Windows positions windows; each monitor's points are its
/// pixels divided by its own DPI scale, so a tour across monitors of different scales still lines up.
/// </remarks>
[SupportedOSPlatform("windows10.0.19041.0")]
static partial class WalkthroughPlatform
{
    const uint MonitorDefaultToPrimary = 1;


    public static bool IsSupported => true;

    public static IWalkthroughOverlay CreateOverlay() => new WindowsWalkthroughOverlay();


    // ---------------------------------------------------------------------------------------------
    // Where things are
    // ---------------------------------------------------------------------------------------------

    internal static WalkthroughScreen DisplayOf(IntPtr monitor)
    {
        var info = new Win32.MONITORINFO { cbSize = (uint)Marshal.SizeOf<Win32.MONITORINFO>() };
        Win32.GetMonitorInfo(monitor, ref info);
        var r = info.rcMonitor;
        var scale = NotchInterop.GetDpiForMonitor(monitor, NotchInterop.MDT_EFFECTIVE_DPI, out var dpi, out _) == 0 && dpi > 0
            ? dpi / 96d
            : 1d;
        var width = r.Right - r.Left;
        var height = r.Bottom - r.Top;
        return new WalkthroughScreen(monitor.ToString(), new Rect(r.Left, r.Top, width, height), new Size(width / scale, height / scale), scale);
    }

    static WalkthroughScreen DisplayAt(Point screen)
        => DisplayOf(Win32.MonitorFromPoint(new Win32.POINT { X = (int)screen.X, Y = (int)screen.Y }, Win32.MONITOR_DEFAULTTONEAREST));

    public static WalkthroughScreen PrimaryDisplay()
        => DisplayOf(Win32.MonitorFromPoint(new Win32.POINT { X = 0, Y = 0 }, MonitorDefaultToPrimary));

    public static WalkthroughSpot? Locate(VisualElement element)
    {
        if (element.Window is not { } window || window.Page is not { } page)
            return null;
        if (window.Handler?.PlatformView is not WinUIWindow native)
            return null;
        if (ViewGeometry.BoundsIn(element, page) is not { } local)
            return null;

        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(native);
        if (hwnd == IntPtr.Zero || !NotchInterop.IsWindowVisible(hwnd))
            return null;

        // Where the page starts inside the window's client area: MAUI can put a title-bar strip above it.
        var pageOrigin = Point.Zero;
        if (page.Handler?.PlatformView is Microsoft.UI.Xaml.FrameworkElement element2)
        {
            try
            {
                var p = element2.TransformToVisual(null).TransformPoint(new global::Windows.Foundation.Point(0, 0));
                pageOrigin = new Point(p.X, p.Y);
            }
            catch (ArgumentException)
            {
            }
        }

        var client = new Win32.POINT { X = 0, Y = 0 };
        if (!ClientToScreen(hwnd, ref client))
            return null;

        var dpi = Win32.GetDpiForWindow(hwnd);
        var scale = dpi <= 0 ? 1d : dpi / 96d;
        var screen = new Rect(
            client.X + (pageOrigin.X + local.X) * scale,
            client.Y + (pageOrigin.Y + local.Y) * scale,
            local.Width * scale,
            local.Height * scale
        );
        var display = DisplayAt(screen.Center);
        return new WalkthroughSpot(display, display.ToLocal(screen));
    }

    public static WalkthroughSpot? LocateScreen(Rect screen)
    {
        var display = DisplayAt(screen.Center);
        return new WalkthroughSpot(display, display.ToLocal(screen));
    }


    // ---------------------------------------------------------------------------------------------
    // Focus
    // ---------------------------------------------------------------------------------------------

    public static object? CaptureFocus()
    {
        var foreground = GetForegroundWindow();
        return foreground == IntPtr.Zero ? null : foreground;
    }

    public static void RestoreFocus(object? token)
    {
        if (token is IntPtr hwnd && hwnd != IntPtr.Zero)
            Win32.SetForegroundWindow(hwnd);
    }


    // ---------------------------------------------------------------------------------------------
    // The MAUI-window overlay is macOS and Linux only; Windows draws its own (see the class note).
    // ---------------------------------------------------------------------------------------------

    public static void InitializeOverlay(object platformWindow) { }

    public static void ShowOverlay(object platformWindow, WalkthroughScreen display, bool takeFocus) { }

    public static void SetOverlayInput(object platformWindow, WalkthroughScreen display, Rect hole, bool passThrough, bool blockBackdrop, Rect callout) { }

    public static void CloseOverlay(object platformWindow) { }

    public static IDisposable WatchKeys(object platformWindow, Action<WalkthroughKey> pressed) => new NoKeys();

    sealed class NoKeys : IDisposable
    {
        public void Dispose() { }
    }


    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ClientToScreen(IntPtr hwnd, ref Win32.POINT point);

    [LibraryImport("user32.dll")]
    private static partial IntPtr GetForegroundWindow();
}
