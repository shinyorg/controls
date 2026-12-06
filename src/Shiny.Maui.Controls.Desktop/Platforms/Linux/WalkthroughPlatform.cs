using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Shiny.Maui.Controls.Desktop.QuickEntry;
using Shiny.Maui.Controls.Infrastructure;

namespace Shiny.Maui.Controls.Desktop.Walkthrough;

/// <summary>
/// GTK4 / X11 backing for the desktop walkthrough: an undecorated transparent window over one monitor,
/// kept above the others, with an input region that leaves the hole (and, without a dim, everything but
/// the card) to the windows underneath.
/// </summary>
/// <remarks>
/// <para>
/// X11 only. Under Wayland a client can neither place a window over another app's nor learn where its
/// own windows are, so <see cref="IsSupported"/> is false there, as it is for the screen glow.
/// </para>
/// <para>
/// Screen coordinates are GDK's logical pixels (monitor geometry); X11 positions are device pixels, so
/// they're divided by the surface's scale on the way in and multiplied on the way out.
/// </para>
/// </remarks>
static unsafe partial class WalkthroughPlatform
{
    const uint KeyEscape = 0xff1b;
    const uint KeyReturn = 0xff0d;
    const uint KeyKeypadEnter = 0xff8d;
    const uint KeyLeft = 0xff51;
    const uint KeyRight = 0xff53;

    static readonly Dictionary<IntPtr, Action<WalkthroughKey>> KeyHandlers = new();
    static readonly object Gate = new();


    public static bool IsSupported => OperatingSystem.IsLinux() && !QuickEntryPlatform.IsWayland;

    public static IWalkthroughOverlay CreateOverlay() => new MauiWalkthroughOverlay();


    // ---------------------------------------------------------------------------------------------
    // Where things are
    // ---------------------------------------------------------------------------------------------

    static List<WalkthroughScreen> Displays()
    {
        var result = new List<WalkthroughScreen>();
        try
        {
            var display = Gtk4Interop.DisplayGetDefault();
            if (display == IntPtr.Zero)
                return result;

            var monitors = Gtk4Interop.DisplayGetMonitors(display);
            var count = Gtk4Interop.ListModelGetNItems(monitors);
            var items = Enumerable.Range(0, (int)count)
                .Select(i => (Index: i, Monitor: Gtk4Interop.ListModelGetItem(monitors, (uint)i)))
                .Where(m => m.Monitor != IntPtr.Zero)
                .ToList();
            foreach (var (index, monitor) in items)
            {
                Gtk4Interop.MonitorGetGeometry(monitor, out var g);
                var connector = Gtk4Interop.MonitorGetConnector(monitor);
                var key = connector == IntPtr.Zero ? index.ToString() : Marshal.PtrToStringUTF8(connector) ?? index.ToString();
                result.Add(new WalkthroughScreen(key, new Rect(g.X, g.Y, g.Width, g.Height), new Size(g.Width, g.Height), 1));
                Gtk4Interop.ObjectUnref(monitor);
            }
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
        }
        return result;
    }

    static WalkthroughScreen DisplayAt(Point point)
    {
        var displays = Displays();
        return displays.FirstOrDefault(d => d.Bounds.Contains(point)) ?? displays.FirstOrDefault() ?? Fallback();
    }

    static WalkthroughScreen Fallback() => new("0", new Rect(0, 0, 1920, 1080), new Size(1920, 1080), 1);

    public static WalkthroughScreen PrimaryDisplay() => Displays().FirstOrDefault() ?? Fallback();

    public static WalkthroughSpot? Locate(VisualElement element)
    {
        if (element.Window is not { } window || window.Page is not { } page)
            return null;
        if (ViewGeometry.BoundsIn(element, page) is not { } local)
            return null;

        var handle = QuickEntryPlatform.GetNativeHandleForGlow(window.Handler?.PlatformView);
        if (handle == IntPtr.Zero || !TryWindowOrigin(handle, out var origin))
            return null;

        var pageOffset = WidgetOffset(QuickEntryPlatform.GetNativeHandleForGlow(page.Handler?.PlatformView), handle);
        var screen = new Rect(origin.X + pageOffset.X + local.X, origin.Y + pageOffset.Y + local.Y, local.Width, local.Height);
        var display = DisplayAt(screen.Center);
        return new WalkthroughSpot(display, display.ToLocal(screen));
    }

    public static WalkthroughSpot? LocateScreen(Rect screen)
    {
        var display = DisplayAt(screen.Center);
        return new WalkthroughSpot(display, display.ToLocal(screen));
    }

    /// <summary>Where the window's content starts on the screen, in logical pixels.</summary>
    static bool TryWindowOrigin(IntPtr window, out Point origin)
    {
        origin = default;
        try
        {
            var surface = Gtk4Interop.NativeGetSurface(window);
            if (surface == IntPtr.Zero)
                return false;

            var xid = Gtk4Interop.X11SurfaceGetXid(surface);
            if (xid == 0)
                return false;

            var display = X11Interop.OpenDisplay(null);
            if (display == IntPtr.Zero)
                return false;

            try
            {
                var root = X11Interop.DefaultRootWindow(display);
                if (TranslateCoordinates(display, (IntPtr)(long)xid, root, 0, 0, out var x, out var y, out _) == 0)
                    return false;

                var scale = Math.Max(1, SurfaceGetScaleFactor(surface));
                // The widget tree can start inside the surface (client-side decoration shadows).
                NativeGetSurfaceTransform(window, out var dx, out var dy);
                origin = new Point(x / (double)scale + dx, y / (double)scale + dy);
                return true;
            }
            finally
            {
                X11Interop.CloseDisplay(display);
            }
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            return false;
        }
    }

    /// <summary>Where a widget sits inside its window; zero where GTK can't say (before 4.12).</summary>
    static Point WidgetOffset(IntPtr widget, IntPtr window)
    {
        if (widget == IntPtr.Zero || widget == window)
            return Point.Zero;
        try
        {
            var from = new GraphenePoint();
            return WidgetComputePoint(widget, window, ref from, out var to) != 0 ? new Point(to.X, to.Y) : Point.Zero;
        }
        catch (EntryPointNotFoundException)
        {
            return Point.Zero;
        }
    }


    // ---------------------------------------------------------------------------------------------
    // Focus: the window manager hands it back when the overlay goes
    // ---------------------------------------------------------------------------------------------

    public static object? CaptureFocus() => null;

    public static void RestoreFocus(object? token) { }


    // ---------------------------------------------------------------------------------------------
    // The overlay window
    // ---------------------------------------------------------------------------------------------

    public static void InitializeOverlay(object platformWindow)
        => QuickEntryPlatform.BeginInvokeOnMainThread(() =>
        {
            var window = QuickEntryPlatform.GetNativeHandleForGlow(platformWindow);
            if (window == IntPtr.Zero)
                return;

            Gtk4Interop.WindowSetDecorated(window, 0);
            Gtk4Interop.WindowSetResizable(window, 0);
            // The screen glow's class: a transparent window and content.
            Gtk4Interop.WidgetAddCssClass(window, "shiny-screen-glow");
            Gtk4Styling.EnsureCss(window);
            Gtk4Interop.WidgetSetVisible(window, 0);
        });

    public static void ShowOverlay(object platformWindow, WalkthroughScreen display, bool takeFocus)
        => QuickEntryPlatform.BeginInvokeOnMainThread(() =>
        {
            var window = QuickEntryPlatform.GetNativeHandleForGlow(platformWindow);
            if (window == IntPtr.Zero)
                return;

            Gtk4Interop.WindowSetDefaultSize(window, (int)display.Size.Width, (int)display.Size.Height);
            Gtk4Interop.WidgetSetVisible(window, 1);
            if (takeFocus)
                Gtk4Interop.WindowPresent(window);
            Place(window, display);
        });

    static void Place(IntPtr window, WalkthroughScreen display)
    {
        try
        {
            var surface = Gtk4Interop.NativeGetSurface(window);
            if (surface == IntPtr.Zero)
                return;
            var xid = Gtk4Interop.X11SurfaceGetXid(surface);
            if (xid == 0)
                return;

            var x11 = X11Interop.OpenDisplay(null);
            if (x11 == IntPtr.Zero)
                return;
            try
            {
                var scale = Math.Max(1, SurfaceGetScaleFactor(surface));
                X11Interop.MoveResizeWindow(
                    x11,
                    (IntPtr)(long)xid,
                    (int)(display.Bounds.X * scale),
                    (int)(display.Bounds.Y * scale),
                    (uint)Math.Max(1, display.Bounds.Width * scale),
                    (uint)Math.Max(1, display.Bounds.Height * scale)
                );
                X11Interop.SetAlwaysOnTop(x11, xid);
                X11Interop.Flush(x11);
            }
            finally
            {
                X11Interop.CloseDisplay(x11);
            }
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
        }
    }

    /// <summary>
    /// The input region: the whole window when the dim blocks (less the hole when it passes clicks
    /// through), always the card. Everything outside the region goes to the windows underneath.
    /// </summary>
    public static void SetOverlayInput(object platformWindow, WalkthroughScreen display, Rect hole, bool passThrough, bool blockBackdrop, Rect callout)
        => QuickEntryPlatform.BeginInvokeOnMainThread(() =>
        {
            var window = QuickEntryPlatform.GetNativeHandleForGlow(platformWindow);
            if (window == IntPtr.Zero)
                return;

            try
            {
                var surface = Gtk4Interop.NativeGetSurface(window);
                if (surface == IntPtr.Zero)
                    return;

                var region = Gtk4Interop.CairoRegionCreate();
                if (region == IntPtr.Zero)
                    return;

                if (blockBackdrop)
                {
                    var all = Int(new Rect(0, 0, display.Size.Width, display.Size.Height));
                    CairoRegionUnionRectangle(region, ref all);
                    if (passThrough && hole.Width > 0 && hole.Height > 0)
                    {
                        var cut = Int(hole);
                        CairoRegionSubtractRectangle(region, ref cut);
                    }
                }

                if (callout.Width > 0 && callout.Height > 0)
                {
                    var card = Int(callout);
                    CairoRegionUnionRectangle(region, ref card);
                }

                Gtk4Interop.SurfaceSetInputRegion(surface, region);
                Gtk4Interop.CairoRegionDestroy(region);
            }
            catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
            {
            }
        });

    static CairoRectangleInt Int(Rect rect) => new()
    {
        X = (int)Math.Floor(rect.X),
        Y = (int)Math.Floor(rect.Y),
        Width = (int)Math.Ceiling(rect.Width),
        Height = (int)Math.Ceiling(rect.Height)
    };

    public static void CloseOverlay(object platformWindow)
        => QuickEntryPlatform.BeginInvokeOnMainThread(() =>
        {
            var window = QuickEntryPlatform.GetNativeHandleForGlow(platformWindow);
            if (window != IntPtr.Zero)
                Gtk4Interop.WidgetSetVisible(window, 0);
        });


    // ---------------------------------------------------------------------------------------------
    // Keys
    // ---------------------------------------------------------------------------------------------

    public static IDisposable WatchKeys(object platformWindow, Action<WalkthroughKey> pressed)
    {
        var window = QuickEntryPlatform.GetNativeHandleForGlow(platformWindow);
        if (window == IntPtr.Zero)
            return new Disposer(null);

        lock (Gate)
            KeyHandlers[window] = pressed;

        QuickEntryPlatform.BeginInvokeOnMainThread(() =>
        {
            var controller = Gtk4Interop.EventControllerKeyNew();
            delegate* unmanaged<IntPtr, uint, uint, uint, IntPtr, int> callback = &OnKeyPressed;
            Gtk4Interop.SignalConnectData(controller, "key-pressed", (IntPtr)callback, window, IntPtr.Zero, 0);
            Gtk4Interop.WidgetAddController(window, controller);
        });

        return new Disposer(() =>
        {
            lock (Gate)
                KeyHandlers.Remove(window);
        });
    }

    [UnmanagedCallersOnly]
    static int OnKeyPressed(IntPtr controller, uint keyval, uint keycode, uint state, IntPtr userData)
    {
        try
        {
            Action<WalkthroughKey>? handler;
            lock (Gate)
                KeyHandlers.TryGetValue(userData, out handler);
            if (handler is null)
                return 0;

            WalkthroughKey? key = keyval switch
            {
                KeyEscape => WalkthroughKey.Skip,
                KeyReturn or KeyKeypadEnter or KeyRight => WalkthroughKey.Next,
                KeyLeft => WalkthroughKey.Back,
                _ => null
            };
            if (key is null)
                return 0;

            var value = key.Value;
            QuickEntryPlatform.BeginInvokeOnMainThread(() => handler(value));
            return 1;
        }
        catch
        {
            return 0;
        }
    }


    sealed class Disposer(Action? dispose) : IDisposable
    {
        Action? action = dispose;

        public void Dispose()
        {
            this.action?.Invoke();
            this.action = null;
        }
    }


    // ---------------------------------------------------------------------------------------------
    // Interop the shared GTK and X11 tables don't have
    // ---------------------------------------------------------------------------------------------

    [StructLayout(LayoutKind.Sequential)]
    struct CairoRectangleInt
    {
        public int X;
        public int Y;
        public int Width;
        public int Height;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct GraphenePoint
    {
        public float X;
        public float Y;
    }

    [LibraryImport("libcairo.so.2", EntryPoint = "cairo_region_union_rectangle")]
    private static partial int CairoRegionUnionRectangle(IntPtr region, ref CairoRectangleInt rectangle);

    [LibraryImport("libcairo.so.2", EntryPoint = "cairo_region_subtract_rectangle")]
    private static partial int CairoRegionSubtractRectangle(IntPtr region, ref CairoRectangleInt rectangle);

    [LibraryImport("libgtk-4.so.1", EntryPoint = "gdk_surface_get_scale_factor")]
    private static partial int SurfaceGetScaleFactor(IntPtr surface);

    [LibraryImport("libgtk-4.so.1", EntryPoint = "gtk_native_get_surface_transform")]
    private static partial void NativeGetSurfaceTransform(IntPtr native, out double x, out double y);

    [LibraryImport("libgtk-4.so.1", EntryPoint = "gtk_widget_compute_point")]
    private static partial int WidgetComputePoint(IntPtr widget, IntPtr target, ref GraphenePoint point, out GraphenePoint result);

    [LibraryImport("libX11.so.6", EntryPoint = "XTranslateCoordinates")]
    private static partial int TranslateCoordinates(IntPtr display, IntPtr source, IntPtr destination, int x, int y, out int destinationX, out int destinationY, out IntPtr child);
}
