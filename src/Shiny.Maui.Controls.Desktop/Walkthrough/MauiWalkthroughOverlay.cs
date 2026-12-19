#if !ANDROID && !IOS && !MACCATALYST
using Microsoft.Maui.Layouts;

namespace Shiny.Maui.Controls.Desktop.Walkthrough;

/// <summary>
/// The overlay on macOS and Linux: one transparent, borderless MAUI window over the whole display, above
/// every other window, holding the walkthrough's scrim and its callout. The platform makes the window
/// see-through, keeps it on top, and decides which of its pixels take clicks.
/// </summary>
sealed class MauiWalkthroughOverlay : IWalkthroughOverlay
{
    public string WindowTitle { get; set; } = "Walkthrough";

    Window? window;
    object? native;
    WalkthroughScrim? scrim;
    AbsoluteLayout? layer;
    WalkthroughCallout? callout;
    IDisposable? keys;


    public WalkthroughScreen? Display { get; private set; }

    public bool SupportsTail => true;


    public async Task<bool> OpenAsync(WalkthroughCallout callout, WalkthroughScrimStyle style, Action backdropTapped, Action<WalkthroughKey> keyPressed)
    {
        if (Application.Current is not { } app)
            return false;

        this.callout = callout;

        var catcher = new BoxView { Color = Colors.Transparent, BackgroundColor = Colors.Transparent };
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => backdropTapped();
        catcher.GestureRecognizers.Add(tap);

        this.scrim = new WalkthroughScrim
        {
            OverlayColor = style.OverlayColor,
            OverlayOpacity = style.OverlayOpacity,
            RingColor = style.RingColor,
            RingThickness = style.RingThickness,
            Opacity = 0
        };

        this.layer = new AbsoluteLayout { SafeAreaEdges = SafeAreaEdges.None };
        AbsoluteLayout.SetLayoutFlags(callout.View, AbsoluteLayoutFlags.None);
        AbsoluteLayout.SetLayoutBounds(callout.View, new Rect(0, 0, AbsoluteLayout.AutoSize, AbsoluteLayout.AutoSize));
        this.layer.Children.Add(callout.View);
        // The scrim resolves its theme colour through a probe it can't parent itself.
        this.layer.Children.Add(this.scrim.ColorProbe);

        var page = new ContentPage
        {
            BackgroundColor = Colors.Transparent,
            Padding = 0,
            SafeAreaEdges = SafeAreaEdges.None,
            Content = new Grid
            {
                SafeAreaEdges = SafeAreaEdges.None,
                Children = { catcher, this.scrim, this.layer }
            }
        };

        var display = WalkthroughPlatform.PrimaryDisplay();
        var w = new Window(page)
        {
            Title = this.WindowTitle,
            Width = display.Size.Width,
            Height = display.Size.Height,
            X = 0,
            Y = 0
        };
        this.window = w;

        var ready = new TaskCompletionSource();
        void OnHandlerChanged(object? sender, EventArgs e)
        {
            if (w.Handler?.PlatformView is { } platform)
            {
                w.HandlerChanged -= OnHandlerChanged;
                this.native = platform;
                ready.TrySetResult();
            }
        }
        w.HandlerChanged += OnHandlerChanged;

        try
        {
            app.OpenWindow(w);
            OnHandlerChanged(w, EventArgs.Empty);
            await ready.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is TimeoutException or InvalidOperationException)
        {
            System.Diagnostics.Debug.WriteLine($"DesktopWalkthrough: the overlay window didn't open: {ex.Message}");
            this.Close();
            return false;
        }

        WalkthroughPlatform.InitializeOverlay(this.native!);
        this.keys = WalkthroughPlatform.WatchKeys(this.native!, keyPressed);
        return true;
    }


    public Task ShowOnAsync(WalkthroughScreen display, bool takeFocus)
    {
        if (this.native is null)
            return Task.CompletedTask;

        var first = this.Display is null;
        if (first || this.Display!.Key != display.Key)
        {
            this.Display = display;
            WalkthroughPlatform.ShowOverlay(this.native, display, first && takeFocus);
        }
        return Task.CompletedTask;
    }


    public double BackdropOpacity
    {
        get => this.scrim?.Opacity ?? 0;
        set
        {
            if (this.scrim is not null)
                this.scrim.Opacity = value;
        }
    }


    public bool BackdropVisible
    {
        get => this.scrim?.IsVisible ?? false;
        set
        {
            if (this.scrim is not null)
                this.scrim.IsVisible = value;
        }
    }


    public Rect Hole
    {
        get => this.scrim?.Hole ?? Rect.Zero;
        set
        {
            if (this.scrim is not null)
                this.scrim.Hole = value;
        }
    }


    public void SetHoleShape(WalkthroughHighlight shape, double cornerRadius)
    {
        if (this.scrim is null)
            return;
        this.scrim.HoleShape = shape;
        this.scrim.HoleCornerRadius = cornerRadius;
    }


    public void SetInput(Rect hole, bool passThrough, bool blockBackdrop, Rect callout)
    {
        if (this.native is not null && this.Display is { } display)
            WalkthroughPlatform.SetOverlayInput(this.native, display, hole, passThrough, blockBackdrop, callout);
    }


    public Task SettleCalloutAsync()
        => this.callout is not null && Application.Current?.Dispatcher is { } dispatcher
            ? this.callout.SettleAsync(dispatcher)
            : Task.CompletedTask;


    public void PlaceCallout(Rect bounds)
    {
        if (this.callout is not null)
            AbsoluteLayout.SetLayoutBounds(this.callout.View, bounds);
    }


    public void Close()
    {
        this.keys?.Dispose();
        this.keys = null;

        if (this.native is not null)
            WalkthroughPlatform.CloseOverlay(this.native);
        this.native = null;

        if (this.layer is not null && this.callout is not null)
            this.layer.Children.Remove(this.callout.View);

        if (this.window is not null)
        {
            try
            {
                Application.Current?.CloseWindow(this.window);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"DesktopWalkthrough: closing the overlay window failed: {ex.Message}");
            }
        }

        this.window = null;
        this.scrim = null;
        this.layer = null;
        this.Display = null;
    }
}
#endif
