#if !ANDROID && !IOS && !MACCATALYST
using Shiny.Maui.Controls.Infrastructure;

namespace Shiny.Maui.Controls.Desktop.Walkthrough;

/// <summary>
/// The desktop walkthrough's surface: gets each step's app state ready, finds its target on screen, and
/// draws in an <see cref="IWalkthroughOverlay"/> above every window, following the target while it moves.
/// </summary>
sealed class DesktopWalkthroughSurface : IWalkthroughSurface
{
    /// <summary>How often a shown step re-measures its target, to follow a window that moves or morphs.</summary>
    static readonly TimeSpan FollowInterval = TimeSpan.FromMilliseconds(80);

    /// <summary>The longest a step waits for its target to stop moving before it shows anyway.</summary>
    static readonly TimeSpan SettleCeiling = TimeSpan.FromMilliseconds(600);

    const string HoleAnimation = "shiny-desktop-walkthrough-hole";
    const string BackdropAnimation = "shiny-desktop-walkthrough-backdrop";

    readonly DesktopWalkthrough owner;
    IWalkthroughOverlay? overlay;
    WalkthroughCallout? callout;
    object? focusToken;
    bool backdropWanted;
    bool backdropShown;
    Rect currentHole = Rect.Zero;
    Size placedSize;
    int remeasureTicks;

    // The step on screen.
    WalkthroughStep? shownStep;
    WalkthroughSpot? shownSpot;
    View? tapTarget;
    TapGestureRecognizer? tapGesture;
    IDispatcherTimer? follow;
    CancellationTokenSource? advance;


    public DesktopWalkthroughSurface(DesktopWalkthrough owner) => this.owner = owner;


    static IDispatcher? Dispatcher => Application.Current?.Dispatcher;


    public bool Begin() => WalkthroughPlatform.IsSupported && Application.Current is not null;


    public void Prepare()
    {
        this.callout = new WalkthroughCallout(this.owner.Next, this.owner.Back, this.owner.Skip);
        this.callout.Apply(this.owner.CalloutStyle(), false);
        this.overlay = WalkthroughPlatform.CreateOverlay();
        this.overlay.WindowTitle = this.owner.WindowTitle;
        this.backdropShown = false;
        this.backdropWanted = false;
        this.currentHole = Rect.Zero;
    }


    public async Task WaitReadyAsync()
    {
        if (this.overlay is null || this.callout is null)
            return;

        var style = new WalkthroughScrimStyle(this.owner.OverlayColor, this.owner.OverlayOpacity, this.owner.RingColor, this.owner.RingThickness);
        if (this.owner.TakeFocus)
            this.focusToken = WalkthroughPlatform.CaptureFocus();

        var opened = await this.overlay.OpenAsync(this.callout, style, this.OnBackdropTapped, this.OnKey).ConfigureAwait(true);
        if (!opened)
        {
            // Nowhere to draw after all: end the run rather than leave it waiting on a window that never came.
            this.overlay = null;
            this.owner.Stop();
            return;
        }

        this.overlay.BackdropVisible = this.owner.UseOverlay;
        this.overlay.BackdropOpacity = 0;
    }


    /// <summary>
    /// The dim fades in with the first step rather than here: until a step has been measured there's no
    /// telling which display the tour is on.
    /// </summary>
    public Task ShowBackdropAsync(bool visible)
    {
        this.backdropWanted = visible;
        return visible ? Task.CompletedTask : this.FadeBackdropAsync(false);
    }


    public async Task<bool> ShowStepAsync(WalkthroughStep step, int index, int count, CancellationToken token)
    {
        if (this.overlay is not { } overlay || this.callout is not { } callout)
            return false;

        var desktop = step as DesktopWalkthroughStep;
        if (desktop?.PrepareAsync is { } prepare)
            await RunPrepareAsync(prepare, desktop.PrepareTimeout, token).ConfigureAwait(true);

        if (token.IsCancellationRequested)
            return false;

        var spot = await this.SettleAsync(step, token).ConfigureAwait(true);
        if (token.IsCancellationRequested)
            return false;

        var display = spot?.Display ?? overlay.Display ?? WalkthroughPlatform.PrimaryDisplay();
        await overlay.ShowOnAsync(display, this.owner.TakeFocus).ConfigureAwait(true);
        if (this.backdropWanted && !this.backdropShown)
            await this.FadeBackdropAsync(true).ConfigureAwait(true);

        this.shownStep = step;
        this.shownSpot = spot;

        var hole = this.HoleFor(step, spot?.Rect);
        overlay.SetHoleShape(step.Highlight ?? this.owner.Highlight, step.HighlightCornerRadius ?? this.owner.HighlightCornerRadius);
        await this.MoveHoleAsync(hole).ConfigureAwait(true);

        callout.Configure(step, index, count, this.owner.CalloutStyle());
        callout.Apply(this.owner.CalloutStyle(), index >= count - 1);
        await overlay.SettleCalloutAsync().ConfigureAwait(true);

        this.WireTargetTap(step, desktop?.ResolveView() ?? step.Target);
        var placement = this.Place(step, hole, spot?.Rect, display);

        await callout.AnimateInAsync(step, placement).ConfigureAwait(true);

        if (!string.IsNullOrWhiteSpace(step.Title) || !string.IsNullOrWhiteSpace(step.Text))
            SemanticScreenReader.Default.Announce(string.Join(". ", new[] { step.Title, step.Text }.Where(t => !string.IsNullOrWhiteSpace(t))));

        this.remeasureTicks = 8;
        this.StartFollowing();
        this.StartAdvanceWhen(desktop);
        return true;
    }


    public void ReleaseStep()
    {
        this.follow?.Stop();
        this.follow = null;
        this.advance?.Cancel();
        this.advance?.Dispose();
        this.advance = null;
        this.UnwireTargetTap();

        if (this.shownStep is DesktopWalkthroughStep { LeaveAsync: { } leave })
            _ = RunQuietlyAsync(leave);

        this.shownStep = null;
        this.shownSpot = null;
    }


    public Task HideStepAsync(WalkthroughStep step) => this.callout?.AnimateOutAsync(step) ?? Task.CompletedTask;


    public async Task EndAsync()
    {
        if (this.overlay is { } overlay)
        {
            await this.MoveHoleAsync(new Rect(this.currentHole.Center.X, this.currentHole.Center.Y, 0, 0), Math.Max(120, this.owner.SpotlightMoveDuration / 2)).ConfigureAwait(true);
            await this.FadeBackdropAsync(false).ConfigureAwait(true);
            overlay.Close();
        }

        WalkthroughPlatform.RestoreFocus(this.focusToken);
        this.focusToken = null;
        this.overlay = null;
        this.callout = null;
        this.currentHole = Rect.Zero;
    }


    // ---------------------------------------------------------------------------------------------
    // Targets
    // ---------------------------------------------------------------------------------------------

    static WalkthroughSpot? Locate(WalkthroughStep step)
    {
        var desktop = step as DesktopWalkthroughStep;
        var view = desktop?.ResolveView() ?? step.Target;
        if (view is not null)
            return ViewGeometry.IsEffectivelyVisible(view) ? WalkthroughPlatform.Locate(view) : null;

        if (desktop?.ScreenTarget?.Invoke() is { } screen)
            return WalkthroughPlatform.LocateScreen(screen);

        return null;
    }


    /// <summary>
    /// Measures until two samples a frame apart agree, so a target whose window is still opening (a notch
    /// morphing out, a window animating in) is pointed at where it lands, not where it was.
    /// </summary>
    async Task<WalkthroughSpot?> SettleAsync(WalkthroughStep step, CancellationToken token)
    {
        var started = DateTime.UtcNow;
        var last = Locate(step);
        while (DateTime.UtcNow - started < SettleCeiling && !token.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(16, token).ConfigureAwait(true);
            }
            catch (OperationCanceledException)
            {
                return last;
            }

            var now = Locate(step);
            if (Same(now, last))
                return now;
            last = now;
        }

        if (last is null && (step is DesktopWalkthroughStep { TargetResolver: not null } || step.Target is not null))
            System.Diagnostics.Debug.WriteLine($"DesktopWalkthrough: step '{step.Name ?? step.Title}' has no target on screen; showing it centred.");
        return last;
    }


    static bool Same(WalkthroughSpot? a, WalkthroughSpot? b)
    {
        if (a is null || b is null)
            return a is null && b is null;
        return a.Display.Key == b.Display.Key
            && Math.Abs(a.Rect.X - b.Rect.X) < 0.5
            && Math.Abs(a.Rect.Y - b.Rect.Y) < 0.5
            && Math.Abs(a.Rect.Width - b.Rect.Width) < 0.5
            && Math.Abs(a.Rect.Height - b.Rect.Height) < 0.5;
    }


    /// <summary>Re-measures the shown step's target on a short clock, and moves the hole and card with it.</summary>
    void StartFollowing()
    {
        if (Dispatcher is not { } dispatcher || this.shownStep is null)
            return;

        this.follow = dispatcher.CreateTimer();
        this.follow.Interval = FollowInterval;
        this.follow.IsRepeating = true;
        this.follow.Tick += (_, _) => this.Follow();
        this.follow.Start();
    }


    void Follow()
    {
        if (this.shownStep is not { } step || this.overlay is not { } overlay)
            return;

        var spot = Locate(step);
        if (Same(spot, this.shownSpot))
        {
            // Still where it was, but the card may have grown: a label measures as nothing until its native
            // view exists, so the first measure of a new card can leave its last row (the nav) outside it.
            if (overlay.Display is { } same && this.CalloutResized(same))
                this.Place(step, this.currentHole, spot?.Rect, same);
            return;
        }

        // Moved to another display (or gone): the step is re-shown there by the next measure that agrees.
        if (spot is not null && overlay.Display is { } display && spot.Display.Key != display.Key)
            return;

        this.shownSpot = spot;
        var hole = this.HoleFor(step, spot?.Rect);
        this.callout?.View.AbortAnimation(HoleAnimation);
        this.currentHole = hole;
        overlay.Hole = hole;
        if (overlay.Display is { } on)
            this.Place(step, hole, spot?.Rect, on);
    }


    // ---------------------------------------------------------------------------------------------
    // Drawing
    // ---------------------------------------------------------------------------------------------

    Rect HoleFor(WalkthroughStep step, Rect? target)
    {
        if (!this.owner.UseOverlay || target is null)
            return Rect.Zero;

        var shape = step.Highlight ?? this.owner.Highlight;
        if (shape == WalkthroughHighlight.None)
            return Rect.Zero;

        return ViewGeometry.Inflate(target.Value, step.HighlightPadding ?? this.owner.HighlightPadding);
    }


    TooltipPlacement Place(WalkthroughStep step, Rect hole, Rect? target, WalkthroughScreen display)
    {
        if (this.overlay is not { } overlay || this.callout is not { } callout)
            return TooltipPlacement.Center;

        Rect? anchor = hole.Width > 0 && hole.Height > 0 ? hole : target;
        var tailed = this.owner.CalloutStyle().DisplayFor(step) is WalkthroughDisplay.Tooltip or WalkthroughDisplay.Popover;

        var layout = callout.View.Place(
            anchor,
            display.Size,
            anchor is null ? TooltipPlacement.Center : step.Placement,
            this.owner.CalloutOffset,
            this.owner.ScreenMargin,
            tailed && overlay.SupportsTail
        );

        overlay.PlaceCallout(layout.Bubble);
        this.placedSize = this.MeasureCallout(display);

        var passThrough = (step.AllowTargetInteraction || step.AdvanceOnTargetTap) && hole.Width > 0 && hole.Height > 0;
        overlay.SetInput(hole, passThrough, this.owner.UseOverlay, layout.Bubble);
        return layout.Placement;
    }


    /// <summary>What the card wants to be now, measured the way placing it measures it.</summary>
    Size MeasureCallout(WalkthroughScreen display)
    {
        if (this.callout is not { } callout)
            return Size.Zero;
        var margin = this.owner.ScreenMargin * 2;
        return ((IView)callout.View).Measure(Math.Max(1, display.Size.Width - margin), Math.Max(1, display.Size.Height - margin));
    }

    bool CalloutResized(WalkthroughScreen display)
    {
        // A measure is cached until something invalidates it, and nothing does when a label's native view
        // arrives after the first measure; for the first few ticks of a step the whole card is asked again.
        if (this.remeasureTicks > 0 && this.callout is { } callout)
        {
            this.remeasureTicks--;
            Invalidate(callout.View);
        }
        var now = this.MeasureCallout(display);
        return now.Width > 0 && now.Height > 0
            && (Math.Abs(now.Width - this.placedSize.Width) > 0.5 || Math.Abs(now.Height - this.placedSize.Height) > 0.5);
    }

    static void Invalidate(IVisualTreeElement element)
    {
        if (element is IView view)
            view.InvalidateMeasure();
        foreach (var child in element.GetVisualChildren())
            Invalidate(child);
    }

    Task MoveHoleAsync(Rect hole) => this.MoveHoleAsync(hole, this.owner.SpotlightMoveDuration);


    Task MoveHoleAsync(Rect hole, uint duration)
    {
        if (this.overlay is not { } overlay || this.callout is not { } callout)
            return Task.CompletedTask;

        var from = this.currentHole;
        if (from.Width <= 0 || from.Height <= 0)
            from = new Rect(hole.Center.X, hole.Center.Y, 0, 0);
        if (hole.Width <= 0 || hole.Height <= 0)
            hole = new Rect(from.Center.X, from.Center.Y, 0, 0);

        this.currentHole = hole;
        if (duration == 0 || from == hole)
        {
            overlay.Hole = hole;
            return Task.CompletedTask;
        }

        var tcs = new TaskCompletionSource();
        new Animation(v => overlay.Hole = ViewGeometry.Lerp(from, hole, v), 0, 1, Easing.CubicInOut)
            .Commit(callout.View, HoleAnimation, 16, duration, finished: (_, _) =>
            {
                overlay.Hole = hole;
                tcs.TrySetResult();
            });
        return tcs.Task;
    }


    Task FadeBackdropAsync(bool visible)
    {
        if (this.overlay is not { } overlay || this.callout is not { } callout)
            return Task.CompletedTask;

        this.backdropShown = visible;
        if (!this.owner.UseOverlay)
        {
            overlay.BackdropOpacity = visible ? 1 : 0;
            return Task.CompletedTask;
        }

        var from = overlay.BackdropOpacity;
        var to = visible ? 1d : 0d;
        var tcs = new TaskCompletionSource();
        new Animation(v => overlay.BackdropOpacity = v, from, to, visible ? Easing.CubicOut : Easing.CubicIn)
            .Commit(callout.View, BackdropAnimation, 16, 200, finished: (_, _) =>
            {
                overlay.BackdropOpacity = to;
                tcs.TrySetResult();
            });
        return tcs.Task;
    }


    // ---------------------------------------------------------------------------------------------
    // Moving on
    // ---------------------------------------------------------------------------------------------

    void OnBackdropTapped()
    {
        if (this.owner.AdvanceOnBackdropTap)
            this.owner.Next();
    }


    void OnKey(WalkthroughKey key)
    {
        if (!this.owner.KeyboardNavigation)
            return;

        switch (key)
        {
            case WalkthroughKey.Next:
                this.owner.Next();
                break;
            case WalkthroughKey.Back:
                this.owner.Back();
                break;
            case WalkthroughKey.Skip:
                this.owner.Skip();
                break;
        }
    }


    void StartAdvanceWhen(DesktopWalkthroughStep? step)
    {
        if (step?.AdvanceWhen is not { } when)
            return;

        var cancel = this.advance = new CancellationTokenSource();
        _ = WaitThenAsync(when, cancel.Token, () =>
        {
            if (ReferenceEquals(this.shownStep, step) && !cancel.IsCancellationRequested)
                this.owner.Next();
        });
    }


    static async Task WaitThenAsync(Func<CancellationToken, Task> when, CancellationToken token, Action then)
    {
        try
        {
            await when(token).ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"DesktopWalkthrough: AdvanceWhen failed: {ex}");
            return;
        }

        if (token.IsCancellationRequested)
            return;

        if (Dispatcher is { } dispatcher)
            dispatcher.Dispatch(then);
        else
            then();
    }


    static async Task RunPrepareAsync(Func<CancellationToken, Task> prepare, TimeSpan timeout, CancellationToken token)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
        limit.CancelAfter(timeout);
        try
        {
            await prepare(limit.Token).WaitAsync(limit.Token).ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            // A step whose app state couldn't be set up still shows: pointing at nothing is better than a
            // tour that stops between steps.
            System.Diagnostics.Debug.WriteLine($"DesktopWalkthrough: PrepareAsync failed: {ex}");
        }
    }


    static async Task RunQuietlyAsync(Func<Task> work)
    {
        try
        {
            await work().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"DesktopWalkthrough: LeaveAsync failed: {ex}");
        }
    }


    /// <summary>"Use the control to continue": a button's Clicked, anything else's tap. See the page walkthrough.</summary>
    void WireTargetTap(WalkthroughStep step, VisualElement? target)
    {
        this.UnwireTargetTap();
        if (!step.AdvanceOnTargetTap || target is not View view)
            return;

        this.tapTarget = view;
        switch (view)
        {
            case Button button:
                button.Clicked += this.OnTargetActivated;
                break;
            case ImageButton imageButton:
                imageButton.Clicked += this.OnTargetActivated;
                break;
            case ShinyButton shinyButton:
                shinyButton.Clicked += this.OnTargetActivated;
                break;
            default:
                this.tapGesture = new TapGestureRecognizer();
                this.tapGesture.Tapped += this.OnTargetActivated;
                view.GestureRecognizers.Add(this.tapGesture);
                break;
        }
    }


    void UnwireTargetTap()
    {
        switch (this.tapTarget)
        {
            case Button button:
                button.Clicked -= this.OnTargetActivated;
                break;
            case ImageButton imageButton:
                imageButton.Clicked -= this.OnTargetActivated;
                break;
            case ShinyButton shinyButton:
                shinyButton.Clicked -= this.OnTargetActivated;
                break;
        }

        if (this.tapTarget is not null && this.tapGesture is not null)
        {
            this.tapGesture.Tapped -= this.OnTargetActivated;
            this.tapTarget.GestureRecognizers.Remove(this.tapGesture);
        }

        this.tapTarget = null;
        this.tapGesture = null;
    }


    void OnTargetActivated(object? sender, EventArgs e) => this.owner.Next();
}
#endif
