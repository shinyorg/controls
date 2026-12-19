using Microsoft.Maui.Layouts;
using Shiny.Maui.Controls.Infrastructure;
using Shiny.Maui.Controls.Themes;

namespace Shiny.Maui.Controls;

/// <summary>The walkthrough-level settings a callout is drawn with, read from its owner each time they apply.</summary>
sealed record WalkthroughCalloutStyle(
    bool UseOverlay,
    Color? CalloutColor,
    Color? CalloutTextColor,
    double CornerRadius,
    double MaxWidth,
    bool ShowNavigation,
    bool ShowStepCounter,
    bool ShowSkip,
    bool ShowBack,
    string NextText,
    string BackText,
    string SkipText,
    string FinishText,
    string StepCounterText = "{0} of {1}"
)
{
    /// <summary>
    /// What a step is actually drawn as. Bare text on live content is unreadable, so a spotlight step
    /// without a backdrop falls back to the card rather than rendering something nobody can see.
    /// </summary>
    public WalkthroughDisplay DisplayFor(WalkthroughStep step)
        => step.Display == WalkthroughDisplay.Spotlight && !this.UseOverlay ? WalkthroughDisplay.Popover : step.Display;
}


/// <summary>
/// The card a walkthrough step says its piece in: title, text or custom content, the "1 of 4" counter,
/// and Skip / Back / Next. Built once per run, configured per step, and animated in and out.
/// </summary>
/// <remarks>
/// Where it goes is the surface's business, not this class's — a page walkthrough puts it in the page's
/// overlay layer, a desktop one in a window above the screen. Anything here works the same in both.
/// </remarks>
sealed class WalkthroughCallout
{
    const double ZoomFrom = 0.85;
    const double PopOvershoot = 1.06;
    const double SlideDistance = 20;

    readonly VerticalStackLayout body;
    readonly Grid navGrid;
    readonly ContentView customHost;
    readonly Label counterLabel;
    readonly Label skipLabel;
    readonly Label backLabel;
    readonly Label nextLabel;


    public WalkthroughCallout(Action next, Action back, Action skip)
    {
        this.customHost = new ContentView { IsVisible = false };

        this.counterLabel = new Label { VerticalOptions = LayoutOptions.Center };
        this.counterLabel.SetDynamicResource(Label.FontSizeProperty, ShinyThemeKeys.Type.LabelSmallSize);

        this.skipLabel = BuildNavLabel(skip);
        this.backLabel = BuildNavLabel(back);
        this.nextLabel = BuildNavLabel(next);
        this.nextLabel.FontAttributes = FontAttributes.Bold;

        var navRow = new HorizontalStackLayout
        {
            Spacing = 18,
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.Center,
            Children = { this.skipLabel, this.backLabel, this.nextLabel }
        };

        this.navGrid = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star)
            },
            ColumnSpacing = 12,
            Margin = new Thickness(0, 12, 0, 0)
        };
        this.navGrid.Add(this.counterLabel, 0);
        this.navGrid.Add(navRow, 1);

        this.body = new VerticalStackLayout
        {
            Spacing = 0,
            Children = { this.customHost, this.navGrid }
        };

        this.View = new TooltipBubble
        {
            Opacity = 0,
            BubbleContent = this.body
        };
    }


    /// <summary>The card itself, for the surface to put somewhere.</summary>
    public TooltipBubble View { get; }


    static Label BuildNavLabel(Action tapped)
    {
        var label = new Label { VerticalOptions = LayoutOptions.Center };
        label.SetDynamicResource(Label.FontSizeProperty, ShinyThemeKeys.Type.LabelLargeSize);

        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => tapped();
        label.GestureRecognizers.Add(tap);
        return label;
    }


    /// <summary>Names the parts after their owner's automation id, for UI tests.</summary>
    public void Name(Element owner)
    {
        AutomationIds.Set(this.View, AutomationIds.For(owner, Walkthrough.CalloutAutomationIdSuffix));
        AutomationIds.Set(this.View.TitleLabel, AutomationIds.For(owner, Walkthrough.TitleAutomationIdSuffix));
        AutomationIds.Set(this.View.TextLabel, AutomationIds.For(owner, Walkthrough.TextAutomationIdSuffix));
        AutomationIds.Set(this.counterLabel, AutomationIds.For(owner, Walkthrough.CounterAutomationIdSuffix));
        AutomationIds.Set(this.skipLabel, AutomationIds.For(owner, Walkthrough.SkipAutomationIdSuffix));
        AutomationIds.Set(this.backLabel, AutomationIds.For(owner, Walkthrough.BackAutomationIdSuffix));
        AutomationIds.Set(this.nextLabel, AutomationIds.For(owner, Walkthrough.NextAutomationIdSuffix));
    }


    /// <summary>Re-applies the walkthrough-level settings, without touching what the step set.</summary>
    public void Apply(WalkthroughCalloutStyle style, bool isLast)
    {
        // A walkthrough callout is a card in the app's own palette rather than a tooltip bubble, so it
        // takes the medium corner rather than the small one.
        this.View.CornerToken = ShinyThemeKeys.Shape.CornerMediumRadius;
        this.View.CornerRadius = style.CornerRadius;
        this.View.MaxBubbleWidth = style.MaxWidth;

        this.nextLabel.Text = isLast ? style.FinishText : style.NextText;
        this.backLabel.Text = style.BackText;
        this.skipLabel.Text = style.SkipText;
    }


    /// <summary>Dresses the card for a step: card or bare text, tail or not, its words, its nav.</summary>
    public void Configure(WalkthroughStep step, int index, int count, WalkthroughCalloutStyle style)
    {
        var view = this.View;
        var display = style.DisplayFor(step);

        var carded = display != WalkthroughDisplay.Spotlight;
        var compact = display == WalkthroughDisplay.Tooltip;
        var tailed = display is WalkthroughDisplay.Tooltip or WalkthroughDisplay.Popover;

        view.HasShadow = carded;
        view.BubblePadding = carded
            ? (compact ? new Thickness(12, 8) : new Thickness(16, 14))
            : new Thickness(4, 2);

        if (carded)
        {
            // Unset means "follow the theme", so the token is what changes between the two presets
            // rather than a resolved colour — otherwise a live theme swap would leave the card behind.
            view.FillToken = ShinyThemeKeys.Color.SurfaceContainerHigh;
            view.TextToken = ShinyThemeKeys.Color.OnSurface;
            view.BubbleColor = style.CalloutColor;
            view.TextColor = style.CalloutTextColor;
        }
        else
        {
            view.BubbleColor = Colors.Transparent;
            view.TextToken = ShinyThemeKeys.Color.InverseOnSurface;
            view.TextColor = style.CalloutTextColor;
        }

        view.ShowTail = tailed;
        view.Title = compact ? null : step.Title;
        view.Text = step.Text;

        var custom = step.ResolveContent();
        if (custom is not null && !ReferenceEquals(this.customHost.Content, custom))
            this.customHost.Content = custom;

        this.customHost.IsVisible = custom is not null;

        var showNav = style.ShowNavigation && !compact;
        this.navGrid.IsVisible = showNav;

        if (showNav)
            this.ConfigureNav(index, count, carded, style);
    }


    void ConfigureNav(int index, int count, bool carded, WalkthroughCalloutStyle style)
    {
        // A spotlight's text sits on the scrim, which is dark in both light and dark themes, so the nav
        // takes the inverse pair. Inside a card it takes the ordinary surface pair.
        var muted = carded ? ShinyThemeKeys.Color.OnSurfaceVariant : ShinyThemeKeys.Color.InverseOnSurface;
        var accent = carded ? ShinyThemeKeys.Color.Primary : ShinyThemeKeys.Color.InversePrimary;

        this.counterLabel.Text = string.Format(System.Globalization.CultureInfo.CurrentCulture, style.StepCounterText, index + 1, count);
        this.counterLabel.IsVisible = style.ShowStepCounter && count > 1;
        this.counterLabel.SetDynamicResource(Label.TextColorProperty, muted);
        this.counterLabel.Opacity = carded ? 1 : 0.75;

        this.skipLabel.Text = style.SkipText;
        this.skipLabel.IsVisible = style.ShowSkip && index < count - 1;
        this.skipLabel.SetDynamicResource(Label.TextColorProperty, muted);
        this.skipLabel.Opacity = carded ? 1 : 0.75;

        this.backLabel.Text = style.BackText;
        this.backLabel.IsVisible = style.ShowBack && index > 0;
        this.backLabel.SetDynamicResource(Label.TextColorProperty, muted);
        this.backLabel.Opacity = carded ? 1 : 0.75;

        this.nextLabel.Text = index >= count - 1 ? style.FinishText : style.NextText;
        this.nextLabel.SetDynamicResource(Label.TextColorProperty, accent);
    }


    /// <summary>
    /// Lets the card size itself to the step's content before anything asks where it goes.
    /// </summary>
    /// <remarks>
    /// Placement is solved from the card's size, and the size is only right once the layout pass has
    /// seen the new content: a Label reports nothing until its platform view exists, which on the first
    /// step it does not. Auto-sizing and giving the dispatcher a turn is what turns a first callout stuck
    /// in the corner into one that lands on its target. The card is at zero opacity throughout, so the
    /// intermediate position is never seen.
    /// </remarks>
    public async Task SettleAsync(IDispatcher dispatcher)
    {
        AbsoluteLayout.SetLayoutBounds(this.View, new Rect(0, 0, AbsoluteLayout.AutoSize, AbsoluteLayout.AutoSize));

        await WaitForLayoutAsync(this.View);

        var tcs = new TaskCompletionSource();
        dispatcher.Dispatch(() => tcs.TrySetResult());
        await tcs.Task;
    }


    /// <summary>Waits until a view has been measured, with a ceiling so a head that never lays it out cannot hang the run.</summary>
    public static async Task WaitForLayoutAsync(VisualElement view)
    {
        if (view.Width > 0 && view.Height > 0)
            return;

        var tcs = new TaskCompletionSource();

        void OnSized(object? sender, EventArgs e)
        {
            if (view.Width > 0 && view.Height > 0)
                tcs.TrySetResult();
        }

        view.SizeChanged += OnSized;
        try
        {
            await Task.WhenAny(tcs.Task, Task.Delay(1_000));
        }
        finally
        {
            view.SizeChanged -= OnSized;
        }
    }


    // ---------------------------------------------------------------------------------------------
    // Motion
    // ---------------------------------------------------------------------------------------------

    public async Task AnimateInAsync(WalkthroughStep step, TooltipPlacement placement)
    {
        var view = this.View;
        var duration = step.DurationIn;
        view.Opacity = 0;
        view.Scale = 1;
        view.TranslationX = 0;
        view.TranslationY = 0;

        try
        {
            switch (step.AnimationIn)
            {
                case WalkthroughAnimation.None:
                    break;

                case WalkthroughAnimation.Slide:
                    var (dx, dy) = SlideFrom(placement);
                    view.TranslationX = dx;
                    view.TranslationY = dy;
                    await Task.WhenAll(
                        view.FadeToAsync(1, duration, Easing.CubicOut),
                        view.TranslateToAsync(0, 0, duration, Easing.CubicOut)
                    );
                    break;

                case WalkthroughAnimation.Zoom:
                    SetGrowthAnchor(view, placement);
                    view.Scale = ZoomFrom;
                    await Task.WhenAll(
                        view.FadeToAsync(1, duration, Easing.CubicOut),
                        view.ScaleToAsync(1, duration, Easing.CubicOut)
                    );
                    break;

                case WalkthroughAnimation.Pop:
                    SetGrowthAnchor(view, placement);
                    view.Scale = ZoomFrom;
                    await Task.WhenAll(
                        view.FadeToAsync(1, Math.Max(1u, duration / 2), Easing.CubicOut),
                        view.ScaleToAsync(PopOvershoot, Math.Max(1u, (uint)(duration * 0.7)), Easing.CubicOut)
                    );
                    await view.ScaleToAsync(1, Math.Max(1u, (uint)(duration * 0.3)), Easing.CubicIn);
                    break;

                default:
                    await view.FadeToAsync(1, duration, Easing.CubicOut);
                    break;
            }
        }
        catch
        {
            // A view detached mid-animation throws rather than completing. Snapped below either way.
        }

        view.Opacity = 1;
        view.Scale = 1;
        view.TranslationX = 0;
        view.TranslationY = 0;
    }


    public async Task AnimateOutAsync(WalkthroughStep step)
    {
        var view = this.View;
        var duration = step.DurationOut;

        try
        {
            switch (step.AnimationOut)
            {
                case WalkthroughAnimation.None:
                    break;

                case WalkthroughAnimation.Slide:
                    await Task.WhenAll(
                        view.FadeToAsync(0, duration, Easing.CubicIn),
                        view.TranslateToAsync(0, SlideDistance, duration, Easing.CubicIn)
                    );
                    break;

                case WalkthroughAnimation.Zoom:
                case WalkthroughAnimation.Pop:
                    await Task.WhenAll(
                        view.FadeToAsync(0, duration, Easing.CubicIn),
                        view.ScaleToAsync(ZoomFrom, duration, Easing.CubicIn)
                    );
                    break;

                default:
                    await view.FadeToAsync(0, duration, Easing.CubicIn);
                    break;
            }
        }
        catch
        {
            // See AnimateInAsync.
        }

        view.Opacity = 0;
        view.Scale = 1;
        view.TranslationX = 0;
        view.TranslationY = 0;
    }


    static void SetGrowthAnchor(TooltipBubble view, TooltipPlacement placement)
    {
        var alongX = view.Width > 0 ? Math.Clamp(view.TailOffset / view.Width, 0, 1) : 0.5;
        var alongY = view.Height > 0 ? Math.Clamp(view.TailOffset / view.Height, 0, 1) : 0.5;

        (view.AnchorX, view.AnchorY) = placement switch
        {
            TooltipPlacement.Top => (alongX, 1d),
            TooltipPlacement.Bottom => (alongX, 0d),
            TooltipPlacement.Left => (1d, alongY),
            TooltipPlacement.Right => (0d, alongY),
            _ => (0.5, 0.5)
        };
    }


    static (double X, double Y) SlideFrom(TooltipPlacement placement) => placement switch
    {
        TooltipPlacement.Top => (0, SlideDistance),
        TooltipPlacement.Bottom => (0, -SlideDistance),
        TooltipPlacement.Left => (SlideDistance, 0),
        TooltipPlacement.Right => (-SlideDistance, 0),
        _ => (0, SlideDistance)
    };
}
