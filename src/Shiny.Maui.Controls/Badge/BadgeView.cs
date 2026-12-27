using Microsoft.Maui.Controls.Shapes;
using Shiny.Maui.Controls.Themes;
using Shiny.Maui.Controls.Infrastructure;

namespace Shiny.Maui.Controls;

/// <summary>
/// Wraps a single content view and overlays a small badge at one of the four corners.
/// The badge is hidden whenever <see cref="Text"/> is empty (and <see cref="IsDot"/> is false).
/// Supports a dot indicator, MaxCount overflow (e.g. "99+"), corner offsets, scale-in animation,
/// and an optional continuous pulse animation.
/// </summary>
[ContentProperty(nameof(Content))]
public partial class BadgeView : Grid, IDisposable
{
    /// <summary>
    /// Appended to the badge view's <see cref="Element.AutomationId"/> to name the badge's label, so a
    /// test can read the count it shows ("3", "99+"). A dot badge has no text.
    /// </summary>
    public const string BadgeAutomationIdSuffix = "_Badge";

    readonly ContentView contentHost;
    readonly Border badgeBorder;
    readonly Label badgeLabel;

    bool isPulseRunning;
    bool currentlyVisible;
    int visibilityRun;

    public BadgeView()
    {
        this.contentHost = new ContentView();

        this.badgeLabel = new Label
        {
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center,
            LineBreakMode = LineBreakMode.NoWrap,
            FontSize = 10,
            FontAttributes = Microsoft.Maui.Controls.FontAttributes.Bold
        };

        this.badgeBorder = new Border
        {
            Padding = new Thickness(6, 2),
            StrokeThickness = 1.5,
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.Start,
            StrokeShape = new RoundRectangle().WithCornerRadius(ShinyThemeKeys.Shape.CornerFullRadius),
            InputTransparent = true,
            IsVisible = false,
            Scale = 0,
            Opacity = 0,
            Content = this.badgeLabel
        };

        this.Children.Add(this.contentHost);
        this.Children.Add(this.badgeBorder);
        AutomationIds.Link(this, this.badgeLabel, BadgeAutomationIdSuffix);

        this.ApplyBadgeVisual(animate: false);

        // MAUI never disposes views: a pulsing badge removed from the tree would otherwise loop its
        // scale animation forever, rooted by the animation ticker, keeping the page alive.
        this.Loaded += (_, _) =>
        {
            this.ReleaseParentClip();
            if (this.IsPulsing && this.currentlyVisible && !this.isPulseRunning)
                this.StartPulse();
        };
        this.Unloaded += (_, _) => this.StopPulse();

        // Last line: replays any styled property that was applied before the
        // children existed. See StyleGuard.
        StyleGuard.MarkReady(this, typeof(BadgeView));
    }

    /// <summary>
    /// The badge overhangs the corner by its offset, outside this view's own bounds. Android lets a
    /// ViewGroup clip each child to the child's bounds (clipChildren is on by default), so any parent
    /// that is not a MAUI layout - a Border, for one - cut the bubble off at the content's edge.
    /// </summary>
    /// <remarks>
    /// Runs on Loaded rather than HandlerChanged: only an attached view has a native parent, and a
    /// re-parented badge loads again. Reserving the overhang inside this view's bounds instead would
    /// grow it, and move every host that centres one (the tab bar's icon over its pill). A parent that
    /// clips to a shape still clips - that is the parent's own choice, and its padding has to leave room.
    /// </remarks>
    void ReleaseParentClip()
    {
#if ANDROID
        // A view with a shadow or clip is wrapped, and the wrapper is what sits in the parent.
        var native = this.Handler?.ContainerView as Android.Views.View
            ?? this.Handler?.PlatformView as Android.Views.View;

        if (native?.Parent is Android.Views.ViewGroup parent)
            parent.SetClipChildren(false);
#endif
    }

    void OnContentChanged() => this.contentHost.Content = this.Content;

    void OnBadgeVisualChanged() => this.ApplyBadgeVisual(animate: true);

    void OnPulsingChanged()
    {
        if (this.IsPulsing && this.currentlyVisible)
            this.StartPulse();
        else
            this.StopPulse();
    }

    void ApplyBadgeVisual(bool animate)
    {
        // Colors / stroke — fall back to theme tokens when the explicit color is unset.
        ThemeProbe.Tint(this.badgeBorder, VisualElement.BackgroundColorProperty, this.BadgeColor, ShinyThemeKeys.Color.Error);

        // Stroke is Brush-typed, so it takes the Brush twin of the token rather than the Color.
        ThemeBrush.Apply(this.badgeBorder, Border.StrokeProperty, this.BadgeBorderColor, ShinyThemeKeys.Brush.Surface);
        this.badgeBorder.StrokeThickness = this.BadgeBorderThickness;
        this.badgeBorder.StrokeShape = new RoundRectangle { CornerRadius = this.CornerRadius };

        // Font / text color
        ThemeProbe.Tint(this.badgeLabel, Label.TextColorProperty, this.BadgeTextColor, ShinyThemeKeys.Color.OnError);
        this.badgeLabel.FontSize = this.FontSize;
        this.badgeLabel.FontAttributes = this.FontAttributes;

        // Dot vs text mode
        if (this.IsDot)
        {
            this.badgeLabel.IsVisible = false;
            SemanticProperties.SetDescription(this.badgeBorder, this.DotText);
            this.badgeBorder.Padding = 0;
            this.badgeBorder.HeightRequest = this.DotSize;
            this.badgeBorder.WidthRequest = this.DotSize;
        }
        else
        {
            this.badgeLabel.IsVisible = true;
            SemanticProperties.SetDescription(this.badgeBorder, null);
            this.badgeBorder.Padding = this.BadgePadding;
            this.badgeBorder.HeightRequest = -1;
            this.badgeBorder.WidthRequest = -1;
            this.badgeLabel.Text = this.ResolveDisplayText();
        }

        // Position the badge at the chosen corner with the offset.
        var (hOpts, vOpts) = this.Position switch
        {
            BadgePosition.TopLeft => (LayoutOptions.Start, LayoutOptions.Start),
            BadgePosition.TopRight => (LayoutOptions.End, LayoutOptions.Start),
            BadgePosition.BottomLeft => (LayoutOptions.Start, LayoutOptions.End),
            BadgePosition.BottomRight => (LayoutOptions.End, LayoutOptions.End),
            _ => (LayoutOptions.End, LayoutOptions.Start)
        };
        this.badgeBorder.HorizontalOptions = hOpts;
        this.badgeBorder.VerticalOptions = vOpts;

        // Offset interpretation: positive X pushes outward horizontally; sign on Y as-given (negative goes up).
        var dx = this.OffsetX;
        var dy = this.OffsetY;
        var signedX = (this.Position == BadgePosition.TopLeft || this.Position == BadgePosition.BottomLeft) ? -dx : dx;
        this.badgeBorder.TranslationX = signedX;
        this.badgeBorder.TranslationY = dy;

        // Show or hide the badge based on text and dot mode.
        var shouldShow = this.IsDot || !string.IsNullOrEmpty(this.Text);
        this.SetBadgeVisible(shouldShow, animate);
    }

    string ResolveDisplayText()
    {
        var text = this.Text ?? string.Empty;
        if (this.MaxCount > 0 && int.TryParse(text, out var n) && n > this.MaxCount)
            return string.Format(System.Globalization.CultureInfo.CurrentCulture, this.OverflowText, this.MaxCount);
        return text;
    }

    void SetBadgeVisible(bool show, bool animate)
    {
        if (show == this.currentlyVisible && this.badgeBorder.IsVisible == show)
        {
            if (show && this.IsPulsing && !this.isPulseRunning)
                this.StartPulse();
            return;
        }

        this.currentlyVisible = show;
        var run = ++this.visibilityRun;

        if (show)
        {
            this.badgeBorder.IsVisible = true;
            if (animate && this.IsAnimated)
            {
                _ = this.AnimateInAsync(run);
            }
            else
            {
                this.badgeBorder.Scale = 1;
                this.badgeBorder.Opacity = 1;
            }

            if (this.IsPulsing)
                this.StartPulse();
        }
        else
        {
            this.StopPulse();
            if (animate && this.IsAnimated)
            {
                _ = this.AnimateOutAsync(run);
            }
            else
            {
                this.badgeBorder.Scale = 0;
                this.badgeBorder.Opacity = 0;
                this.badgeBorder.IsVisible = false;
            }
        }
    }

    async Task AnimateInAsync(int run)
    {
        Microsoft.Maui.Controls.ViewExtensions.CancelAnimations(this.badgeBorder);
        this.badgeBorder.Scale = 0;
        this.badgeBorder.Opacity = 0;
        try
        {
            await Task.WhenAll(
                this.badgeBorder.ScaleToAsync(1, 180, Easing.SpringOut),
                this.badgeBorder.FadeToAsync(1, 150)
            );
        }
        catch
        {
            // View can be detached mid-animation; snap to the final state below.
        }

        // A newer show or hide owns the badge now - it sets its own final state.
        if (run != this.visibilityRun)
            return;

        this.badgeBorder.Scale = 1;
        this.badgeBorder.Opacity = 1;
    }

    async Task AnimateOutAsync(int run)
    {
        Microsoft.Maui.Controls.ViewExtensions.CancelAnimations(this.badgeBorder);
        try
        {
            await Task.WhenAll(
                this.badgeBorder.ScaleToAsync(0, 140, Easing.CubicIn),
                this.badgeBorder.FadeToAsync(0, 140)
            );
        }
        catch
        {
            // See note in AnimateInAsync.
        }

        // Showing the badge again cancels this animation, and a cancelled animation still resumes
        // here. Hiding the border now would leave the badge with its text but no bubble.
        if (run != this.visibilityRun)
            return;

        this.badgeBorder.Scale = 0;
        this.badgeBorder.Opacity = 0;
        this.badgeBorder.IsVisible = false;
    }

    async void StartPulse()
    {
        if (this.isPulseRunning)
            return;

        this.isPulseRunning = true;
        var run = ++this.pulseRun;
        try
        {
            while (this.isPulseRunning && run == this.pulseRun && this.IsPulsing && this.currentlyVisible)
            {
                try
                {
                    var cancelled = await this.badgeBorder.ScaleToAsync(1.18, 500, Easing.SinInOut);
                    if (!this.isPulseRunning || run != this.pulseRun || !this.IsPulsing || !this.currentlyVisible)
                        break;

                    // With system animations off (Remove animations, Battery Saver, animator scale 0)
                    // MAUI finishes each scale at once and reports it cancelled. Looping on that never
                    // gives the UI thread back, so the badge stops pulsing instead (an ANR on Android).
                    if (cancelled)
                        break;

                    cancelled = await this.badgeBorder.ScaleToAsync(1.0, 500, Easing.SinInOut);
                    if (cancelled)
                        break;
                }
                catch
                {
                    // Mid-animation detach — exit the loop cleanly.
                    break;
                }
            }
        }
        finally
        {
            // A newer run may have started while this one was unwinding; it owns the flag now.
            if (run == this.pulseRun)
            {
                this.isPulseRunning = false;
                if (this.currentlyVisible)
                    this.badgeBorder.Scale = 1;
            }
        }
    }

    int pulseRun;

    void StopPulse()
    {
        this.isPulseRunning = false;
        this.pulseRun++;
        Microsoft.Maui.Controls.ViewExtensions.CancelAnimations(this.badgeBorder);
        if (this.currentlyVisible)
            this.badgeBorder.Scale = 1;
    }

    public void Dispose()
    {
        this.StopPulse();
        GC.SuppressFinalize(this);
    }
}
