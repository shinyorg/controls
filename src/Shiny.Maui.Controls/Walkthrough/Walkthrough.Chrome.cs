using Microsoft.Maui.Layouts;
using Shiny.Maui.Controls.Infrastructure;

namespace Shiny.Maui.Controls;

/// <summary>
/// The page surface: what a running walkthrough puts in the page's overlay layer — the scrim, the tap
/// shields around its cut-out, and the callout (see <see cref="WalkthroughCallout"/>).
/// </summary>
public partial class Walkthrough
{
    const int ShieldCount = 4;


    void BuildChrome()
    {
        if (this.layer is null || this.scrim is not null)
            return;

        this.scrim = new WalkthroughScrim { Opacity = 0 };
        AbsoluteLayout.SetLayoutFlags(this.scrim, AbsoluteLayoutFlags.All);
        AbsoluteLayout.SetLayoutBounds(this.scrim, new Rect(0, 0, 1, 1));
        this.layer.Children.Add(this.scrim);

        // A GraphicsView cannot hold children, so the probe that resolves the scrim's theme colour has
        // to be parented by someone. It only resolves a resource; it paints nothing.
        this.layer.Children.Add(this.scrim.ColorProbe);

        // Transparent panels that fence off the backdrop. Four of them rather than one full-screen
        // catcher because that is what lets the hole pass touches through to the real control: hit
        // testing has no notion of a hole, so the hole has to be a gap between shields.
        this.shields = new BoxView[ShieldCount];
        for (var i = 0; i < ShieldCount; i++)
        {
            var shield = new BoxView { Color = Colors.Transparent, BackgroundColor = Colors.Transparent };
            AbsoluteLayout.SetLayoutFlags(shield, AbsoluteLayoutFlags.None);
            AbsoluteLayout.SetLayoutBounds(shield, Rect.Zero);

            var tap = new TapGestureRecognizer();
            tap.Tapped += this.OnBackdropTapped;
            shield.GestureRecognizers.Add(tap);

            this.shields[i] = shield;
            this.layer.Children.Add(shield);
        }

        this.BuildCallout();
        this.NameChrome();
        this.ApplyChrome();
    }


    void NameChrome() => this.callout?.Name(this);


    void BuildCallout()
    {
        if (this.layer is null)
            return;

        this.callout = new WalkthroughCallout(this.Next, this.Back, this.Skip);
        AbsoluteLayout.SetLayoutFlags(this.callout.View, AbsoluteLayoutFlags.None);
        AbsoluteLayout.SetLayoutBounds(this.callout.View, new Rect(0, 0, AbsoluteLayout.AutoSize, AbsoluteLayout.AutoSize));
        this.layer.Children.Add(this.callout.View);
    }


    /// <summary>The walkthrough-level settings the callout is drawn with, as they are now.</summary>
    WalkthroughCalloutStyle CalloutStyle() => new(
        this.UseOverlay,
        this.CalloutColor,
        this.CalloutTextColor,
        this.CalloutCornerRadius,
        this.MaxCalloutWidth,
        this.ShowNavigation,
        this.ShowStepCounter,
        this.ShowSkip,
        this.ShowBack,
        this.NextText,
        this.BackText,
        this.SkipText,
        this.FinishText,
        this.StepCounterText
    );


    void TeardownChrome()
    {
        if (this.layer is not null)
        {
            if (this.scrim is not null)
            {
                this.layer.Children.Remove(this.scrim);
                this.layer.Children.Remove(this.scrim.ColorProbe);
            }

            if (this.shields is not null)
            {
                foreach (var shield in this.shields)
                    this.layer.Children.Remove(shield);
            }

            if (this.callout is not null)
                this.layer.Children.Remove(this.callout.View);
        }

        this.scrim = null;
        this.shields = null;
        this.callout = null;
        this.currentHole = Rect.Zero;
    }


    /// <summary>Re-applies everything that is a walkthrough-level setting rather than a per-step one.</summary>
    void ApplyChrome()
    {
        if (this.scrim is not null)
        {
            this.scrim.IsVisible = this.UseOverlay;
            this.scrim.OverlayColor = this.OverlayColor;
            this.scrim.OverlayOpacity = this.OverlayOpacity;
            this.scrim.HoleCornerRadius = this.HighlightCornerRadius;
            this.scrim.RingColor = this.RingColor;
            this.scrim.RingThickness = this.RingThickness;
        }

        this.callout?.Apply(this.CalloutStyle(), this.CurrentStepIndex >= this.StepCount - 1);
    }


    // ---------------------------------------------------------------------------------------------
    // Per-step configuration
    // ---------------------------------------------------------------------------------------------

    bool IWalkthroughSurface.Begin()
    {
        this.root = PageOverlay.GetOrCreateRoot(this);
        return this.root is not null;
    }


    void IWalkthroughSurface.Prepare()
    {
        if (this.root is null)
            return;

        this.layer = PageOverlay.GetOrCreateLayer<PageOverlay.WalkthroughLayer>(this.root, PageOverlay.Layers.Walkthrough);
        this.BuildChrome();
    }


    Task IWalkthroughSurface.WaitReadyAsync()
        => this.root is null ? Task.CompletedTask : WalkthroughCallout.WaitForLayoutAsync(this.root);


    Task IWalkthroughSurface.ShowBackdropAsync(bool visible) => this.FadeScrimAsync(visible);


    async Task<bool> IWalkthroughSurface.ShowStepAsync(WalkthroughStep step, int index, int count, CancellationToken token)
    {
        var target = this.ResolveTarget(step);

        if (target is not null && (step.ScrollToTarget ?? this.ScrollToTarget))
            await this.ScrollIntoViewAsync(target, token);

        if (token.IsCancellationRequested)
            return false;

        var root = this.layer?.Parent as Layout;
        var container = root is null ? Size.Zero : new Size(root.Width, root.Height);
        var targetRect = target is not null && root is not null ? ViewGeometry.BoundsIn(target, root) : null;

        var hole = this.HoleFor(step, targetRect);
        await this.MoveHoleAsync(hole, step);

        if (this.callout is { } callout)
        {
            callout.Configure(step, index, count, this.CalloutStyle());
            await callout.SettleAsync(this.Dispatcher);
        }

        this.WireTargetTap(step, target);
        this.UpdateShields(step, hole, container);

        var placement = this.PlaceCallout(step, hole, targetRect, container);
        if (this.callout is { } shown)
            await shown.AnimateInAsync(step, placement);

        return true;
    }


    void IWalkthroughSurface.ReleaseStep() => this.UnwireTargetTap();


    Task IWalkthroughSurface.HideStepAsync(WalkthroughStep step)
        => this.callout?.AnimateOutAsync(step) ?? Task.CompletedTask;


    async Task IWalkthroughSurface.EndAsync()
    {
        // The spotlight shrinking away as the dim lifts is what makes the end read as "you are back in
        // the app" rather than a layer blinking out.
        await this.ShrinkHoleAsync();
        await this.FadeScrimAsync(false);
        this.TeardownChrome();
    }


    TooltipPlacement PlaceCallout(WalkthroughStep step, Rect hole, Rect? targetRect, Size container)
    {
        var view = this.callout?.View;
        if (view is null || container.Width <= 0 || container.Height <= 0)
            return TooltipPlacement.Center;

        // Placed against the cut-out where there is one, so the gap is measured from the edge of the
        // lit area rather than from the control inside it.
        Rect? anchor = hole.Width > 0 && hole.Height > 0 ? hole : targetRect;

        var display = this.CalloutStyle().DisplayFor(step);
        var tailed = display is WalkthroughDisplay.Tooltip or WalkthroughDisplay.Popover;

        // On a foldable the callout is placed inside the segment its target is in (a centred one in the
        // larger half, or the top half of a tabletop), so it never opens across the hinge from what it
        // points at. With no fold - or no posture source - the segment is the whole container.
        var segment = new Rect(0, 0, container.Width, container.Height);
        if ((view.Parent as VisualElement)?.FoldIn() is { } fold)
        {
            segment = anchor is { } a
                ? FoldLayout.SegmentContaining(segment, fold, a.Center)
                : FoldLayout.SegmentFor(segment, fold, FoldPreference.Top, ((IView)this).FlowDirection == FlowDirection.RightToLeft);
        }

        var local = anchor is { } target
            ? new Rect(target.X - segment.X, target.Y - segment.Y, target.Width, target.Height)
            : (Rect?)null;

        var layout = view.Place(
            local,
            segment.Size,
            anchor is null ? TooltipPlacement.Center : step.Placement,
            this.CalloutOffset,
            this.ScreenMargin,
            tailed
        );

        var bubble = layout.Bubble;
        AbsoluteLayout.SetLayoutBounds(view, new Rect(bubble.X + segment.X, bubble.Y + segment.Y, bubble.Width, bubble.Height));
        return layout.Placement;
    }


    /// <summary>
    /// Fences off the backdrop around the cut-out.
    /// </summary>
    /// <remarks>
    /// With no pass-through wanted, one shield covers the lot. With it wanted, four shields frame the
    /// hole and leave it open, so a tap inside reaches the real control while every tap outside is
    /// still the walkthrough's. There is no way to punch a hole in hit testing itself.
    /// </remarks>
    void UpdateShields(WalkthroughStep step, Rect hole, Size container)
    {
        if (this.shields is null)
            return;

        // No backdrop means the app is fully live: catching taps would be the opposite of what
        // UseOverlay="False" asks for.
        if (!this.UseOverlay || container.Width <= 0 || container.Height <= 0)
        {
            foreach (var shield in this.shields)
                shield.IsVisible = false;

            return;
        }

        var passThrough = (step.AllowTargetInteraction || step.AdvanceOnTargetTap)
            && hole.Width > 0
            && hole.Height > 0;

        Rect[] rects;
        if (!passThrough)
        {
            rects = [new Rect(0, 0, container.Width, container.Height), Rect.Zero, Rect.Zero, Rect.Zero];
        }
        else
        {
            var top = Math.Clamp(hole.Top, 0, container.Height);
            var bottom = Math.Clamp(hole.Bottom, 0, container.Height);
            var left = Math.Clamp(hole.Left, 0, container.Width);
            var right = Math.Clamp(hole.Right, 0, container.Width);

            rects =
            [
                new Rect(0, 0, container.Width, top),
                new Rect(0, bottom, container.Width, Math.Max(0, container.Height - bottom)),
                new Rect(0, top, left, Math.Max(0, bottom - top)),
                new Rect(right, top, Math.Max(0, container.Width - right), Math.Max(0, bottom - top))
            ];
        }

        for (var i = 0; i < this.shields.Length; i++)
        {
            var rect = rects[i];
            this.shields[i].IsVisible = rect.Width > 0 && rect.Height > 0;
            AbsoluteLayout.SetLayoutBounds(this.shields[i], rect);
        }
    }


    void OnBackdropTapped(object? sender, TappedEventArgs e)
    {
        if (this.AdvanceOnBackdropTap)
            this.Next();
    }


    // ---------------------------------------------------------------------------------------------
    // Motion
    // ---------------------------------------------------------------------------------------------

    async Task FadeScrimAsync(bool visible)
    {
        if (this.scrim is null || !this.UseOverlay)
            return;

        try
        {
            await this.scrim.FadeToAsync(visible ? 1 : 0, 200, visible ? Easing.CubicOut : Easing.CubicIn);
        }
        catch
        {
            // A view detached mid-animation throws rather than completing. Snapped below either way.
        }
        this.scrim.Opacity = visible ? 1 : 0;
    }


    /// <summary>
    /// Slides the cut-out from where it is to where the next step wants it — the travelling spotlight.
    /// </summary>
    Task MoveHoleAsync(Rect hole, WalkthroughStep step)
    {
        if (this.scrim is null)
            return Task.CompletedTask;

        var shape = step.Highlight ?? this.Highlight;
        this.scrim.HoleShape = shape;
        this.scrim.HoleCornerRadius = step.HighlightCornerRadius ?? this.HighlightCornerRadius;

        var from = this.currentHole;

        // Nothing to travel from on the first step (or after a step that had no target): grow out of
        // the destination's own centre instead of sliding in from the top-left corner.
        if (from.Width <= 0 || from.Height <= 0)
            from = new Rect(hole.Center.X, hole.Center.Y, 0, 0);

        // Nothing to travel to: shrink into the current centre rather than collapsing towards the origin.
        if (hole.Width <= 0 || hole.Height <= 0)
            hole = new Rect(from.Center.X, from.Center.Y, 0, 0);

        this.currentHole = hole;
        return this.AnimateHoleAsync(from, hole, this.SpotlightMoveDuration);
    }


    /// <summary>Collapses the spotlight to nothing as the run ends.</summary>
    Task ShrinkHoleAsync()
    {
        if (this.scrim is null || this.currentHole.Width <= 0 || this.currentHole.Height <= 0)
            return Task.CompletedTask;

        var from = this.currentHole;
        var to = new Rect(from.Center.X, from.Center.Y, 0, 0);
        this.currentHole = to;
        return this.AnimateHoleAsync(from, to, Math.Max(120, this.SpotlightMoveDuration / 2));
    }


    Task AnimateHoleAsync(Rect from, Rect to, uint duration)
    {
        var target = this.scrim;
        if (target is null)
            return Task.CompletedTask;

        if (duration == 0)
        {
            target.Hole = to;
            return Task.CompletedTask;
        }

        var tcs = new TaskCompletionSource();
        var animation = new Microsoft.Maui.Controls.Animation(
            v => target.Hole = ViewGeometry.Lerp(from, to, v),
            0,
            1,
            Easing.CubicInOut
        );

        // Named so a move already in flight is replaced rather than fighting the new one — a user
        // clicking Next twice quickly would otherwise leave two animations writing the same property.
        animation.Commit(
            this,
            "shiny-walkthrough-hole",
            16,
            duration,
            finished: (_, _) =>
            {
                target.Hole = to;
                tcs.TrySetResult();
            }
        );

        return tcs.Task;
    }
}
