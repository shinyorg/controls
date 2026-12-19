using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml.Input;
using Shiny.Maui.Controls.Desktop.Notch;
using Shiny.Maui.Controls.Desktop.TrayIcon;
using Shiny.Maui.Controls.Themes;
using Win32 = Shiny.Maui.Controls.Desktop.QuickEntry.QuickEntryInterop;
using SDColor = System.Drawing.Color;
using WinUIWindow = Microsoft.UI.Xaml.Window;

namespace Shiny.Maui.Controls.Desktop.Walkthrough;

/// <summary>
/// The desktop walkthrough's overlay on Windows: the dim, its hole and ring rendered with GDI+ into a
/// layered window over the monitor, and the card in a small borderless window of its own beside the target.
/// </summary>
/// <remarks>
/// <para>
/// A WinUI 3 window has no per-pixel alpha, so the see-through MAUI window macOS and Linux use isn't
/// available (the screen glow hits the same wall). A layered window takes a premultiplied ARGB bitmap
/// through <c>UpdateLayeredWindow</c>, and its pixels with zero alpha are left out of hit testing by the
/// system — which is exactly a click-through hole. A hole that should block clicks is painted at alpha 1:
/// invisible, but solid to the mouse.
/// </para>
/// <para>
/// The card can't draw its tail outside its own window, so it has none here. The dim is redrawn only
/// when something changes, at most about thirty times a second, because each push copies the whole
/// monitor's bitmap.
/// </para>
/// </remarks>
[SupportedOSPlatform("windows10.0.19041.0")]
sealed class WindowsWalkthroughOverlay : IWalkthroughOverlay
{
    public string WindowTitle { get; set; } = "Walkthrough";

    const uint WmMouseActivate = 0x0021;
    const uint WmLButtonUp = 0x0202;
    const int MaNoActivate = 3;
    const string DimClass = "ShinyWalkthroughDim";
    static readonly TimeSpan RenderInterval = TimeSpan.FromMilliseconds(33);

    static readonly NativeMethods.WndProcDelegate DimProc = WndProc;
    static readonly Dictionary<IntPtr, WindowsWalkthroughOverlay> ByHwnd = new();
    static bool classRegistered;

    IntPtr dim;
    Bitmap? surface;
    Graphics? canvas;
    Window? cardWindow;
    IntPtr cardHwnd;
    WalkthroughCallout? callout;
    WalkthroughScrimStyle style = new(null, 0.6, null, 0);
    Action backdropTapped = () => { };
    bool focusPending;

    Rect hole;
    WalkthroughHighlight shape = WalkthroughHighlight.RoundedRectangle;
    double cornerRadius = 10;
    double opacity;
    bool visible = true;
    bool passThrough;
    bool dirty;
    IDispatcherTimer? renderTimer;


    public WalkthroughScreen? Display { get; private set; }

    public bool SupportsTail => false;


    public async Task<bool> OpenAsync(WalkthroughCallout callout, WalkthroughScrimStyle style, Action backdropTapped, Action<WalkthroughKey> keyPressed)
    {
        if (Application.Current is not { } app)
            return false;

        this.callout = callout;
        this.style = style;
        this.backdropTapped = backdropTapped;

        this.dim = CreateDim();
        if (this.dim == IntPtr.Zero)
            return false;
        ByHwnd[this.dim] = this;

        callout.View.HorizontalOptions = LayoutOptions.Fill;
        callout.View.VerticalOptions = LayoutOptions.Fill;
        var page = new ContentPage
        {
            Padding = 0,
            BackgroundColor = Colors.Transparent,
            Content = new Grid { Children = { callout.View } }
        };
        var w = new Window(page)
        {
            Title = this.WindowTitle,
            Width = 360,
            Height = 240,
            X = -32000,
            Y = -32000
        };
        this.cardWindow = w;

        var ready = new TaskCompletionSource<WinUIWindow>();
        void OnHandlerChanged(object? sender, EventArgs e)
        {
            if (w.Handler?.PlatformView is WinUIWindow native)
            {
                w.HandlerChanged -= OnHandlerChanged;
                ready.TrySetResult(native);
            }
        }
        w.HandlerChanged += OnHandlerChanged;

        WinUIWindow card;
        try
        {
            app.OpenWindow(w);
            OnHandlerChanged(w, EventArgs.Empty);
            card = await ready.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is TimeoutException or InvalidOperationException)
        {
            System.Diagnostics.Debug.WriteLine($"DesktopWalkthrough: the card window didn't open: {ex.Message}");
            this.Close();
            return false;
        }

        this.cardHwnd = WinRT.Interop.WindowNative.GetWindowHandle(card);
        InitializeCard(card, this.cardHwnd);
        WatchKeys(card, keyPressed);
        return true;
    }


    static IntPtr CreateDim()
    {
        if (!classRegistered)
        {
            var wc = new NativeMethods.WNDCLASSEX
            {
                cbSize = (uint)Marshal.SizeOf<NativeMethods.WNDCLASSEX>(),
                lpfnWndProc = Marshal.GetFunctionPointerForDelegate(DimProc),
                hInstance = NativeMethods.GetModuleHandle(null),
                lpszClassName = DimClass
            };
            NativeMethods.RegisterClassEx(ref wc);
            classRegistered = true;
        }

        // Layered for per-pixel alpha; no-activate so a click on the dim never takes focus from the card.
        const int exStyle = Win32.WS_EX_LAYERED | Win32.WS_EX_NOACTIVATE | Win32.WS_EX_TOOLWINDOW | Win32.WS_EX_TOPMOST;
        return NativeMethods.CreateWindowEx(
            exStyle, DimClass, null, Win32.WS_POPUP,
            0, 0, 1, 1, IntPtr.Zero, IntPtr.Zero, NativeMethods.GetModuleHandle(null), IntPtr.Zero
        );
    }


    static IntPtr WndProc(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam)
    {
        if (message == WmMouseActivate)
            return MaNoActivate;

        if (message == WmLButtonUp && ByHwnd.TryGetValue(hwnd, out var overlay))
            overlay.backdropTapped();

        return NativeMethods.DefWindowProc(hwnd, message, wParam, lParam);
    }


    /// <summary>A frameless, topmost window out of the taskbar and Alt+Tab, clipped to the card's corners.</summary>
    static void InitializeCard(WinUIWindow window, IntPtr hwnd)
    {
        var appWindow = NotchWindowPlatform.GetAppWindow(window, hwnd);
        if (appWindow?.Presenter is OverlappedPresenter presenter)
        {
            presenter.SetBorderAndTitleBar(false, false);
            presenter.IsResizable = false;
            presenter.IsMaximizable = false;
            presenter.IsMinimizable = false;
            presenter.IsAlwaysOnTop = true;
        }
        if (appWindow != null)
            appWindow.IsShownInSwitchers = false;

        var windowStyle = (long)Win32.GetWindowLongPtr(hwnd, NotchInterop.GWL_STYLE);
        windowStyle &= ~(NotchInterop.WS_CAPTION | NotchInterop.WS_THICKFRAME | NotchInterop.WS_SYSMENU);
        windowStyle |= Win32.WS_POPUP;
        Win32.SetWindowLongPtr(hwnd, NotchInterop.GWL_STYLE, (IntPtr)windowStyle);

        var ex = (long)Win32.GetWindowLongPtr(hwnd, Win32.GWL_EXSTYLE);
        ex |= Win32.WS_EX_TOOLWINDOW;
        ex &= ~(long)Win32.WS_EX_APPWINDOW;
        Win32.SetWindowLongPtr(hwnd, Win32.GWL_EXSTYLE, (IntPtr)ex);

        Win32.SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0,
            Win32.SWP_NOMOVE | Win32.SWP_NOSIZE | NotchInterop.SWP_NOZORDER | Win32.SWP_NOACTIVATE | NotchInterop.SWP_FRAMECHANGED);

        // The region is the outline; DWM mustn't round it a second time.
        var corner = NotchInterop.DWMWCP_DONOTROUND;
        Win32.DwmSetWindowAttribute(hwnd, Win32.DWMWA_WINDOW_CORNER_PREFERENCE, in corner, sizeof(int));

        window.SystemBackdrop = null;
        NotchWindowPlatform.CollapseTitleBar(window);
        Win32.ShowWindow(hwnd, Win32.SW_HIDE);
    }


    static void WatchKeys(WinUIWindow window, Action<WalkthroughKey> pressed)
    {
        if (window.Content is not Microsoft.UI.Xaml.UIElement content)
            return;

        content.AddHandler(
            Microsoft.UI.Xaml.UIElement.KeyDownEvent,
            new KeyEventHandler((_, e) =>
            {
                WalkthroughKey? key = e.Key switch
                {
                    global::Windows.System.VirtualKey.Escape => WalkthroughKey.Skip,
                    global::Windows.System.VirtualKey.Enter or global::Windows.System.VirtualKey.Right => WalkthroughKey.Next,
                    global::Windows.System.VirtualKey.Left => WalkthroughKey.Back,
                    _ => null
                };
                if (key is null)
                    return;
                e.Handled = true;
                pressed(key.Value);
            }),
            true
        );
    }


    // ---------------------------------------------------------------------------------------------
    // Showing
    // ---------------------------------------------------------------------------------------------

    public Task ShowOnAsync(WalkthroughScreen display, bool takeFocus)
    {
        if (this.dim == IntPtr.Zero)
            return Task.CompletedTask;

        var first = this.Display is null;
        if (!first && this.Display!.Key == display.Key)
            return Task.CompletedTask;

        this.Display = display;
        this.focusPending |= first && takeFocus;

        var width = Math.Max(1, (int)display.Bounds.Width);
        var height = Math.Max(1, (int)display.Bounds.Height);
        this.canvas?.Dispose();
        this.surface?.Dispose();
        this.surface = new Bitmap(width, height, PixelFormat.Format32bppPArgb);
        this.canvas = Graphics.FromImage(this.surface);
        this.canvas.SmoothingMode = SmoothingMode.AntiAlias;

        Win32.SetWindowPos(this.dim, Win32.HWND_TOPMOST, (int)display.Bounds.X, (int)display.Bounds.Y, width, height, Win32.SWP_NOACTIVATE);
        this.Render();
        if (this.visible)
            Win32.ShowWindow(this.dim, Win32.SW_SHOWNOACTIVATE);
        return Task.CompletedTask;
    }


    public double BackdropOpacity
    {
        get => this.opacity;
        set
        {
            this.opacity = value;
            this.Invalidate();
        }
    }


    public bool BackdropVisible
    {
        get => this.visible;
        set
        {
            this.visible = value;
            if (this.dim != IntPtr.Zero && this.Display is not null)
                Win32.ShowWindow(this.dim, value ? Win32.SW_SHOWNOACTIVATE : Win32.SW_HIDE);
        }
    }


    public Rect Hole
    {
        get => this.hole;
        set
        {
            this.hole = value;
            this.Invalidate();
        }
    }


    public void SetHoleShape(WalkthroughHighlight shape, double cornerRadius)
    {
        this.shape = shape;
        this.cornerRadius = cornerRadius;
        this.Invalidate();
    }


    public void SetInput(Rect hole, bool passThrough, bool blockBackdrop, Rect callout)
    {
        // The card is its own window, so it always takes clicks; without a dim there's nothing else to block.
        if (this.passThrough == passThrough)
            return;
        this.passThrough = passThrough;
        this.Invalidate();
    }


    public async Task SettleCalloutAsync()
    {
        if (this.callout is null)
            return;

        await WalkthroughCallout.WaitForLayoutAsync(this.callout.View).ConfigureAwait(true);
        if (Application.Current?.Dispatcher is { } dispatcher)
        {
            var turn = new TaskCompletionSource();
            dispatcher.Dispatch(() => turn.TrySetResult());
            await turn.Task.ConfigureAwait(true);
        }
    }


    public void PlaceCallout(Rect bounds)
    {
        if (this.cardHwnd == IntPtr.Zero || this.Display is not { } display || this.callout is null)
            return;

        var scale = display.Scale;
        var x = (int)Math.Round(display.Bounds.X + bounds.X * scale);
        var y = (int)Math.Round(display.Bounds.Y + bounds.Y * scale);
        var w = Math.Max(1, (int)Math.Round(bounds.Width * scale));
        var h = Math.Max(1, (int)Math.Round(bounds.Height * scale));

        // Topmost again, so it sits above the dim (also topmost) rather than under it.
        Win32.SetWindowPos(this.cardHwnd, Win32.HWND_TOPMOST, x, y, w, h, Win32.SWP_NOACTIVATE | Win32.SWP_SHOWWINDOW);
        var radius = ThemeTokens.IsSet(this.callout.View.CornerRadius) ? this.callout.View.CornerRadius : 12;
        NotchWindowPlatform.Clip(this.cardHwnd, w, h, new CornerRadius(radius), scale);

        if (this.focusPending)
        {
            this.focusPending = false;
            Win32.SetForegroundWindow(this.cardHwnd);
        }
    }


    public void Close()
    {
        this.renderTimer?.Stop();
        this.renderTimer = null;

        if (this.dim != IntPtr.Zero)
        {
            ByHwnd.Remove(this.dim);
            NativeMethods.DestroyWindow(this.dim);
            this.dim = IntPtr.Zero;
        }

        this.canvas?.Dispose();
        this.surface?.Dispose();
        this.canvas = null;
        this.surface = null;

        if (this.cardWindow is not null)
        {
            try
            {
                Application.Current?.CloseWindow(this.cardWindow);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"DesktopWalkthrough: closing the card window failed: {ex.Message}");
            }
        }

        this.cardWindow = null;
        this.cardHwnd = IntPtr.Zero;
        this.Display = null;
    }


    // ---------------------------------------------------------------------------------------------
    // Rendering the dim
    // ---------------------------------------------------------------------------------------------

    /// <summary>Redraws on the next tick, so an animation setting the hole every frame pushes at most ~30 bitmaps a second.</summary>
    void Invalidate()
    {
        this.dirty = true;
        if (this.renderTimer is null && Application.Current?.Dispatcher is { } dispatcher)
        {
            this.renderTimer = dispatcher.CreateTimer();
            this.renderTimer.Interval = RenderInterval;
            this.renderTimer.IsRepeating = true;
            this.renderTimer.Tick += (_, _) =>
            {
                if (!this.dirty)
                {
                    this.renderTimer?.Stop();
                    return;
                }
                this.Render();
            };
        }
        if (this.renderTimer is { IsRunning: false } timer)
            timer.Start();
    }


    void Render()
    {
        this.dirty = false;
        if (this.canvas is not { } g || this.surface is null || this.Display is not { } display || this.dim == IntPtr.Zero)
            return;

        g.CompositingMode = CompositingMode.SourceCopy;
        g.Clear(SDColor.Transparent);

        var strength = Math.Clamp(this.style.OverlayOpacity * this.opacity, 0, 1);
        if (this.visible && strength > 0)
        {
            var c = this.style.OverlayColor ?? Colors.Black;
            using (var fill = new SolidBrush(SDColor.FromArgb(ToByte(strength), ToByte(c.Red), ToByte(c.Green), ToByte(c.Blue))))
                g.FillRectangle(fill, 0, 0, this.surface.Width, this.surface.Height);

            if (this.hole.Width > 0 && this.hole.Height > 0 && this.shape != WalkthroughHighlight.None)
            {
                using var path = HolePath(this.hole, this.shape, this.cornerRadius, display.Scale);
                // Alpha 0 lets clicks through to the window underneath; alpha 1 looks the same and blocks them.
                using (var cut = new SolidBrush(SDColor.FromArgb(this.passThrough ? 0 : 1, 0, 0, 0)))
                    g.FillPath(cut, path);

                if (this.style.RingThickness > 0 && this.style.RingColor is { } ring)
                {
                    g.CompositingMode = CompositingMode.SourceOver;
                    using var pen = new Pen(SDColor.FromArgb(ToByte(ring.Alpha), ToByte(ring.Red), ToByte(ring.Green), ToByte(ring.Blue)), (float)(this.style.RingThickness * display.Scale));
                    g.DrawPath(pen, path);
                }
            }
        }

        this.Push(display);
    }


    static GraphicsPath HolePath(Rect hole, WalkthroughHighlight shape, double cornerRadius, double scale)
    {
        var x = (float)(hole.X * scale);
        var y = (float)(hole.Y * scale);
        var w = (float)(hole.Width * scale);
        var h = (float)(hole.Height * scale);
        var path = new GraphicsPath();

        switch (shape)
        {
            case WalkthroughHighlight.Rectangle:
                path.AddRectangle(new RectangleF(x, y, w, h));
                break;

            case WalkthroughHighlight.Circle:
                var d = Math.Max(w, h);
                path.AddEllipse(x + (w - d) / 2, y + (h - d) / 2, d, d);
                break;

            case WalkthroughHighlight.Ellipse:
                path.AddEllipse(x, y, w, h);
                break;

            default:
                var r = (float)Math.Min(cornerRadius * scale, Math.Min(w, h) / 2);
                if (r <= 0)
                {
                    path.AddRectangle(new RectangleF(x, y, w, h));
                    break;
                }
                var dr = r * 2;
                path.AddArc(x, y, dr, dr, 180, 90);
                path.AddArc(x + w - dr, y, dr, dr, 270, 90);
                path.AddArc(x + w - dr, y + h - dr, dr, dr, 0, 90);
                path.AddArc(x, y + h - dr, dr, dr, 90, 90);
                path.CloseFigure();
                break;
        }
        return path;
    }


    void Push(WalkthroughScreen display)
    {
        if (this.surface is null)
            return;

        var screenDc = Win32.GetDC(IntPtr.Zero);
        var memoryDc = Win32.CreateCompatibleDC(screenDc);
        var bitmap = IntPtr.Zero;
        var previous = IntPtr.Zero;
        try
        {
            bitmap = this.surface.GetHbitmap(SDColor.FromArgb(0));
            previous = Win32.SelectObject(memoryDc, bitmap);

            var destination = new Win32.POINT { X = (int)display.Bounds.X, Y = (int)display.Bounds.Y };
            var size = new Win32.SIZE { Width = this.surface.Width, Height = this.surface.Height };
            var source = new Win32.POINT { X = 0, Y = 0 };
            var blend = new Win32.BLENDFUNCTION
            {
                BlendOp = Win32.AC_SRC_OVER,
                BlendFlags = 0,
                SourceConstantAlpha = 255,
                AlphaFormat = Win32.AC_SRC_ALPHA
            };
            Win32.UpdateLayeredWindow(this.dim, screenDc, ref destination, ref size, memoryDc, ref source, 0, ref blend, Win32.ULW_ALPHA);
        }
        finally
        {
            if (previous != IntPtr.Zero)
                Win32.SelectObject(memoryDc, previous);
            if (bitmap != IntPtr.Zero)
                NativeMethods.DeleteObject(bitmap);
            Win32.DeleteDC(memoryDc);
            Win32.ReleaseDC(IntPtr.Zero, screenDc);
        }
    }


    static int ToByte(double value) => (int)Math.Round(Math.Clamp(value, 0, 1) * 255);
}
