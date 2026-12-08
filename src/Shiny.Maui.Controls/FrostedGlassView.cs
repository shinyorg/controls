using Shiny.Maui.Controls.Infrastructure;
namespace Shiny.Maui.Controls;

/// <summary>
/// A view that applies a frosted glass (blur) effect behind its content.
/// On iOS/macCatalyst uses UIVisualEffectView with UIBlurEffect for true real-time backdrop blur.
/// On Android 12+ captures the background behind the view and applies RenderEffect blur.
/// Falls back to a semi-transparent tinted background on unsupported platforms.
/// </summary>
[ContentProperty(nameof(GlassContent))]
public class FrostedGlassView : ContentView
{
    public static readonly BindableProperty GlassContentProperty = BindableProperty.Create(
        nameof(GlassContent),
        typeof(View),
        typeof(FrostedGlassView),
        null,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(FrostedGlassView), () =>
            {
                ((FrostedGlassView)b).BuildLayout();
            }));

    public static readonly BindableProperty BlurRadiusProperty = BindableProperty.Create(
        nameof(BlurRadius),
        typeof(double),
        typeof(FrostedGlassView),
        20d,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(FrostedGlassView), () =>
            {
                ((FrostedGlassView)b).UpdateEffect();
            }));

    public static readonly BindableProperty TintColorProperty = BindableProperty.Create(
        nameof(TintColor),
        typeof(Color),
        typeof(FrostedGlassView),
        Color.FromRgba(255, 255, 255, 128),
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(FrostedGlassView), () =>
            {
                ((FrostedGlassView)b).UpdateTint();
            }));

    public static readonly BindableProperty TintOpacityProperty = BindableProperty.Create(
        nameof(TintOpacity),
        typeof(double),
        typeof(FrostedGlassView),
        0.6,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(FrostedGlassView), () =>
            {
                ((FrostedGlassView)b).UpdateTint();
            }));

    public static readonly BindableProperty CornerRadiusProperty = BindableProperty.Create(
        nameof(CornerRadius),
        typeof(double),
        typeof(FrostedGlassView),
        0d,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(FrostedGlassView), () =>
            {
                ((FrostedGlassView)b).UpdateCornerRadius();
            }));

    public View? GlassContent
    {
        get => (View?)GetValue(GlassContentProperty);
        set => SetValue(GlassContentProperty, value);
    }

    public double BlurRadius
    {
        get => (double)GetValue(BlurRadiusProperty);
        set => SetValue(BlurRadiusProperty, value);
    }

    public Color TintColor
    {
        get => (Color)GetValue(TintColorProperty);
        set => SetValue(TintColorProperty, value);
    }

    public double TintOpacity
    {
        get => (double)GetValue(TintOpacityProperty);
        set => SetValue(TintOpacityProperty, value);
    }

    public double CornerRadius
    {
        get => (double)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    readonly Grid rootGrid;
    readonly BoxView tintOverlay;
    readonly ContentView contentHost;
    Border? clipBorder;

    public FrostedGlassView()
    {
        tintOverlay = new BoxView
        {
            Color = TintColor,
            Opacity = TintOpacity
        };

        contentHost = new ContentView();

        rootGrid = new Grid();
        rootGrid.Children.Add(tintOverlay);
        rootGrid.Children.Add(contentHost);

        clipBorder = new Border
        {
            StrokeThickness = 0,
            Stroke = Colors.Transparent,
            Padding = 0,
            BackgroundColor = Colors.Transparent,
            Content = rootGrid
        };
        UpdateCornerRadius();

        BackgroundColor = Colors.Transparent;
        rootGrid.BackgroundColor = Colors.Transparent;
        Content = clipBorder;

        // Last line: replays any styled property that was applied before the
        // children existed. See StyleGuard.
        StyleGuard.MarkReady(this, typeof(FrostedGlassView));
    }

    void BuildLayout()
    {
        contentHost.Content = GlassContent;
    }

    void UpdateTint()
    {
        tintOverlay.Color = TintColor;
        tintOverlay.Opacity = TintOpacity;
#if IOS || MACCATALYST
        if (blurEffectView != null)
            tintOverlay.Opacity = TintOpacity * 0.4;
#endif
    }

    void UpdateCornerRadius()
    {
        if (clipBorder != null)
        {
            clipBorder.StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle
            {
                CornerRadius = new Microsoft.Maui.CornerRadius(CornerRadius)
            };
        }
        ApplyPlatformBlur();
    }

    void UpdateEffect()
    {
        ApplyPlatformBlur();
    }

    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();
        ApplyPlatformBlur();
    }

    void ApplyPlatformBlur()
    {
#if IOS || MACCATALYST
        ApplyiOSBlur();
#elif ANDROID
        ApplyAndroidBlur();
#endif
    }

#if IOS || MACCATALYST
    UIKit.UIVisualEffectView? blurEffectView;

    void ApplyiOSBlur()
    {
        if (Handler?.PlatformView is not UIKit.UIView nativeView)
            return;

        // Remove existing blur view
        if (blurEffectView != null)
        {
            blurEffectView.RemoveFromSuperview();
            blurEffectView.Dispose();
            blurEffectView = null;
        }

        // Clear all backgrounds in the native view hierarchy so blur shows through
        ClearNativeBackgrounds(nativeView);

        // Pick style based on app theme for natural frosted appearance
        var blurStyle = Application.Current?.UserAppTheme == AppTheme.Dark
            ? UIKit.UIBlurEffectStyle.SystemUltraThinMaterialDark
            : UIKit.UIBlurEffectStyle.SystemUltraThinMaterialLight;

        var blurEffect = UIKit.UIBlurEffect.FromStyle(blurStyle);
        blurEffectView = new UIKit.UIVisualEffectView(blurEffect)
        {
            AutoresizingMask = UIKit.UIViewAutoresizing.FlexibleWidth | UIKit.UIViewAutoresizing.FlexibleHeight,
            Frame = nativeView.Bounds
        };

        if (CornerRadius > 0)
        {
            blurEffectView.Layer.CornerRadius = (nfloat)CornerRadius;
            blurEffectView.ClipsToBounds = true;
        }

        nativeView.InsertSubview(blurEffectView, 0);
        nativeView.ClipsToBounds = true;

        // UIVisualEffectView provides its own tint, so reduce our overlay
        tintOverlay.Opacity = TintOpacity * 0.4;
    }

    static void ClearNativeBackgrounds(UIKit.UIView view)
    {
        view.BackgroundColor = UIKit.UIColor.Clear;
        view.Opaque = false;
        foreach (var subview in view.Subviews)
        {
            // Only clear container views, not actual content views
            if (subview is not UIKit.UIVisualEffectView &&
                subview is not UIKit.UILabel &&
                subview is not UIKit.UIImageView)
            {
                subview.BackgroundColor = UIKit.UIColor.Clear;
                subview.Opaque = false;
            }
        }
    }
#endif

#if ANDROID
    BackdropBlurLayer? backdrop;

    /// <remarks>
    /// The capture-and-blur machinery lives in <see cref="BackdropBlurLayer"/>, shared with the theme's
    /// glass material. This view uses it without the shader optics - frosted, not glass - and keeps its
    /// own tint overlay above the content host as it always has.
    /// </remarks>
    void ApplyAndroidBlur()
    {
        if (Handler?.PlatformView is not Android.Views.View nativeView)
            return;

        nativeView.SetBackgroundColor(Android.Graphics.Color.Transparent);

        if (!OperatingSystem.IsAndroidVersionAtLeast(31))
            return;

        // A new native view (re-parenting rebuilds handlers) needs a new capture listener.
        backdrop?.Detach();
        backdrop = new BackdropBlurLayer(nativeView);
        backdrop.Configure((float)BlurRadius, (float)CornerRadius, 0f, null, null);
        backdrop.Attach();
    }
#endif
}
