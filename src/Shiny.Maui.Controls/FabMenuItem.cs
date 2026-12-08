using System.Windows.Input;
using Microsoft.Maui.Controls.Shapes;
using Shiny.Maui.Controls.Infrastructure;
using Shiny.Maui.Controls.Themes;

namespace Shiny.Maui.Controls;

/// <summary>
/// A single action inside a <see cref="FabMenu"/>.
/// <para>
/// Renders as one filled capsule ("pill") holding the label and the icon, with the icon on the edge
/// nearest the main FAB so every icon sits on the FAB's axis; the whole row is a single tap target.
/// An item with no <see cref="Text"/> collapses to a plain circle of <see cref="Size"/>.
/// </para>
/// </summary>
public class FabMenuItem : ContentView, ITapTarget
{
    const double DefaultSize = 44;
    const double DefaultIconSize = 20;
    const double DefaultFabSize = 56;

    const double LabelPadding = 18;
    const double LabelSpacing = 12;

    readonly Border pill;
    readonly HorizontalStackLayout pillContent;
    readonly Label label;
    readonly Image iconImage;
    readonly TapGestureRecognizer tap;

    // Set by the owning FabMenu - the icon sits on the edge closest to the main FAB.
    bool isLeading;
    double axisSize = DefaultFabSize;


    public FabMenuItem()
    {
        label = new Label
        {
            VerticalTextAlignment = TextAlignment.Center,
            HorizontalTextAlignment = TextAlignment.Center,
            LineBreakMode = LineBreakMode.NoWrap,
            VerticalOptions = LayoutOptions.Center,
            IsVisible = false
        }.WithFontSize(ShinyThemeKeys.Type.LabelLargeSize);
        label.FontAttributes = Microsoft.Maui.Controls.FontAttributes.Bold;

        iconImage = new Image
        {
            WidthRequest = DefaultIconSize,
            HeightRequest = DefaultIconSize,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Aspect = Aspect.AspectFit,
            IsVisible = false
        };

        pillContent = new HorizontalStackLayout
        {
            Spacing = LabelSpacing,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center
        };
        pillContent.Add(label);
        pillContent.Add(iconImage);

        pill = new Border
        {
            Padding = 0,
            StrokeShape = new RoundRectangle
            {
                CornerRadius = new CornerRadius(DefaultSize / 2)
            },
            Content = pillContent,
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.Center,
            // No outline by default - the fill and the shadow carry the edge. BorderThickness opts in.
            StrokeThickness = 0
        };

        // Theme defaults - overridden if the consumer sets the explicit color properties.
        pill.SetDynamicResource(Border.StrokeProperty, ShinyThemeKeys.Brush.OutlineVariant);
        ApplyTextColor();

        // The pill is a control surface. Under a glass theme it becomes glass tinted with its own
        // primary fill; ApplyPillMaterial explains the rest.
        ShinyMaterial.SetManageShadow(pill, false);
        ShinyMaterial.SetFallbackToken(pill, ShinyMaterial.HostFill);
        ShinyMaterial.SetStrokeToken(pill, ShinyThemeKeys.Brush.OutlineVariant);
        this.SetDynamicResource(ThemeControlRecipeProperty, ShinyThemeKeys.Material.Control);
        pill.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == VisualElement.BackgroundColorProperty.PropertyName)
                this.ApplyPillMaterial();
        };

        tap = new TapGestureRecognizer();
        tap.Tapped += OnTapped;
        pill.GestureRecognizers.Add(tap);

        Content = pill;
        HorizontalOptions = LayoutOptions.End;
        AnchorX = 1;
        AnchorY = 0.5;

        UpdateLayout();

        // Last line: replays any styled property that was applied before the
        // children existed. See StyleGuard.
        StyleGuard.MarkReady(this, typeof(FabMenuItem));
    }


    public static readonly BindableProperty IconProperty = BindableProperty.Create(
        nameof(Icon),
        typeof(ImageSource),
        typeof(FabMenuItem),
        null,
        propertyChanged: (b, _, n) => StyleGuard.WhenReady(b, typeof(FabMenuItem), () =>
        {
            var item = (FabMenuItem)b;
            item.iconImage.Source = n as ImageSource;
            item.iconImage.IsVisible = n is not null;
            item.UpdateLayout();
        }));
    public ImageSource? Icon
    {
        get => (ImageSource?)GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public static readonly BindableProperty TextProperty = BindableProperty.Create(
        nameof(Text),
        typeof(string),
        typeof(FabMenuItem),
        null,
        propertyChanged: (b, _, n) => StyleGuard.WhenReady(b, typeof(FabMenuItem), () =>
        {
            var item = (FabMenuItem)b;
            item.label.Text = n as string ?? string.Empty;
            item.label.IsVisible = !string.IsNullOrEmpty(item.label.Text);
            item.UpdateLayout();
        }));
    public string? Text
    {
        get => (string?)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public static readonly BindableProperty CommandProperty = BindableProperty.Create(
        nameof(Command),
        typeof(ICommand),
        typeof(FabMenuItem),
        null);
    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    public static readonly BindableProperty CommandParameterProperty = BindableProperty.Create(
        nameof(CommandParameter),
        typeof(object),
        typeof(FabMenuItem),
        null);
    public object? CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    /// <summary>Fill of the pill. Unset, it is the theme primary.</summary>
    public static readonly BindableProperty FabBackgroundColorProperty = BindableProperty.Create(
        nameof(FabBackgroundColor),
        typeof(Color),
        typeof(FabMenuItem),
        null,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(FabMenuItem), () =>
        {
            var item = (FabMenuItem)b;
            item.ApplyPillBackground();
            item.ApplyTextColor();
        }));
    public Color? FabBackgroundColor
    {
        get => (Color?)GetValue(FabBackgroundColorProperty);
        set => SetValue(FabBackgroundColorProperty, value);
    }

    /// <summary>Outline stroke of the pill. Defaults to the theme outline-variant hairline.</summary>
    public static readonly BindableProperty BorderColorProperty = BindableProperty.Create(
        nameof(BorderColor),
        typeof(Color),
        typeof(FabMenuItem),
        null,
        propertyChanged: (b, _, n) => StyleGuard.WhenReady(b, typeof(FabMenuItem), () =>
        {
            var item = (FabMenuItem)b;
            ThemeBrush.Apply(item.pill, Border.StrokeProperty, n as Color, ShinyThemeKeys.Brush.OutlineVariant);
        }));
    public Color? BorderColor
    {
        get => (Color?)GetValue(BorderColorProperty);
        set => SetValue(BorderColorProperty, value);
    }

    /// <summary>Outline thickness of the pill. 0 (the default) draws none.</summary>
    public static readonly BindableProperty BorderThicknessProperty = BindableProperty.Create(
        nameof(BorderThickness),
        typeof(double),
        typeof(FabMenuItem),
        0.0,
        propertyChanged: (b, _, n) => StyleGuard.WhenReady(b, typeof(FabMenuItem), () =>
        {
            ((FabMenuItem)b).pill.StrokeThickness = (double)n;
        }));
    public double BorderThickness
    {
        get => (double)GetValue(BorderThicknessProperty);
        set => SetValue(BorderThicknessProperty, value);
    }

    public static readonly BindableProperty TextColorProperty = BindableProperty.Create(
        nameof(TextColor),
        typeof(Color),
        typeof(FabMenuItem),
        null,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(FabMenuItem), () =>
        {
            ((FabMenuItem)b).ApplyTextColor();
        }));

    /// <summary>
    /// Colour of the label. Unset, it is the theme on-primary over the theme primary fill, and white
    /// over a <see cref="FabBackgroundColor"/> of your own.
    /// </summary>
    public Color? TextColor
    {
        get => (Color?)GetValue(TextColorProperty);
        set => SetValue(TextColorProperty, value);
    }

    /// <summary>No longer used: the pill is a single fill, <see cref="FabBackgroundColor"/>.</summary>
    [Obsolete("The FabMenuItem pill is one fill now - set FabBackgroundColor (and TextColor) instead.")]
    public static readonly BindableProperty LabelBackgroundColorProperty = BindableProperty.Create(
        nameof(LabelBackgroundColor),
        typeof(Color),
        typeof(FabMenuItem),
        null);

    /// <summary>No longer used: the pill is a single fill, <see cref="FabBackgroundColor"/>.</summary>
    [Obsolete("The FabMenuItem pill is one fill now - set FabBackgroundColor (and TextColor) instead.")]
    public Color? LabelBackgroundColor
    {
        get => (Color?)GetValue(LabelBackgroundColorProperty);
        set => SetValue(LabelBackgroundColorProperty, value);
    }

    public static readonly BindableProperty FontSizeProperty = BindableProperty.Create(
        nameof(FontSize),
        typeof(double),
        typeof(FabMenuItem),
        ThemeTokens.Unset,
        propertyChanged: (b, _, n) => StyleGuard.WhenReady(b, typeof(FabMenuItem), () =>
        {
            ((FabMenuItem)b).label.SetTokenOrValue(Label.FontSizeProperty, (double)n, ShinyThemeKeys.Type.LabelLargeSize);
        }));
    public double FontSize
    {
        get => (double)GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }

    public static readonly BindableProperty FontAttributesProperty = BindableProperty.Create(
        nameof(FontAttributes),
        typeof(FontAttributes),
        typeof(FabMenuItem),
        Microsoft.Maui.Controls.FontAttributes.Bold,
        propertyChanged: (b, _, n) => StyleGuard.WhenReady(b, typeof(FabMenuItem), () =>
        {
            ((FabMenuItem)b).label.FontAttributes = (FontAttributes)n;
        }));
    public FontAttributes FontAttributes
    {
        get => (FontAttributes)GetValue(FontAttributesProperty);
        set => SetValue(FontAttributesProperty, value);
    }

    /// <summary>Pill height - and the diameter when the item has no <see cref="Text"/>.</summary>
    public static readonly BindableProperty SizeProperty = BindableProperty.Create(
        nameof(Size),
        typeof(double),
        typeof(FabMenuItem),
        DefaultSize,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(FabMenuItem), () =>
        {
            ((FabMenuItem)b).UpdateLayout();
        }));
    public double Size
    {
        get => (double)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    public static readonly BindableProperty IconSizeProperty = BindableProperty.Create(
        nameof(IconSize),
        typeof(double),
        typeof(FabMenuItem),
        DefaultIconSize,
        propertyChanged: (b, _, n) => StyleGuard.WhenReady(b, typeof(FabMenuItem), () =>
        {
            var item = (FabMenuItem)b;
            var s = (double)n;
            item.iconImage.WidthRequest = s;
            item.iconImage.HeightRequest = s;
            item.UpdateLayout();
        }));
    public double IconSize
    {
        get => (double)GetValue(IconSizeProperty);
        set => SetValue(IconSizeProperty, value);
    }

    public static readonly BindableProperty HasShadowProperty = BindableProperty.Create(
        nameof(HasShadow),
        typeof(bool),
        typeof(FabMenuItem),
        true,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(FabMenuItem), () =>
        {
            ((FabMenuItem)b).ApplyShadow();
        }));
    public bool HasShadow
    {
        get => (bool)GetValue(HasShadowProperty);
        set => SetValue(HasShadowProperty, value);
    }


    public static readonly BindableProperty UseFeedbackProperty = BindableProperty.Create(
        nameof(UseFeedback),
        typeof(bool),
        typeof(FabMenuItem),
        true);
    public bool UseFeedback
    {
        get => (bool)GetValue(UseFeedbackProperty);
        set => SetValue(UseFeedbackProperty, value);
    }


    public event EventHandler? Clicked;


    void ITapTarget.Invoke() => Invoke();

    internal void Invoke()
    {
        if (UseFeedback)
            FeedbackHelper.Execute(this, nameof(Clicked));

        Clicked?.Invoke(this, EventArgs.Empty);
        if (Command?.CanExecute(CommandParameter) == true)
            Command.Execute(CommandParameter);
    }

    /// <summary>
    /// Called by the owning <see cref="FabMenu"/>. Puts the icon on the side nearest the main FAB
    /// and insets the pill so every icon centre lands on the main FAB's vertical axis.
    /// </summary>
    internal void ApplyAxis(double fabSize, bool leading)
    {
        var orderChanged = this.isLeading != leading;
        this.isLeading = leading;
        this.axisSize = fabSize;

        var options = leading ? LayoutOptions.Start : LayoutOptions.End;
        HorizontalOptions = options;
        pill.HorizontalOptions = options;
        AnchorX = leading ? 0 : 1;

        if (orderChanged)
        {
            pillContent.Clear();
            if (leading)
            {
                pillContent.Add(iconImage);
                pillContent.Add(label);
            }
            else
            {
                pillContent.Add(label);
                pillContent.Add(iconImage);
            }
        }
        UpdateLayout();
    }

    void OnTapped(object? sender, TappedEventArgs e) => Invoke();

    void UpdateLayout()
    {
        var hasText = label.IsVisible;
        var hasIcon = iconImage.IsVisible;
        var size = Size;

        pill.HeightRequest = size;
        pill.MinimumWidthRequest = size;
        pill.StrokeShape = new RoundRectangle
        {
            CornerRadius = new CornerRadius(size / 2)
        };

        if (hasText)
        {
            pill.WidthRequest = -1;
            // The icon side is inset so the icon's centre sits Size/2 from the pill edge - where a
            // text-less circle's centre sits - which keeps every icon on the main FAB's axis.
            var iconInset = hasIcon ? Math.Max(0, (size - IconSize) / 2) : LabelPadding;
            pill.Padding = isLeading
                ? new Thickness(iconInset, 0, LabelPadding, 0)
                : new Thickness(LabelPadding, 0, iconInset, 0);
            pillContent.Spacing = hasIcon ? LabelSpacing : 0;
        }
        else
        {
            pill.WidthRequest = size;
            pill.Padding = 0;
            pillContent.Spacing = 0;
        }

        // Line the icon centre up with the main FAB's axis.
        var inset = Math.Max(0, (axisSize - size) / 2);
        pill.Margin = isLeading
            ? new Thickness(inset, 0, 0, 0)
            : new Thickness(0, 0, inset, 0);

        ApplyPillBackground();
        ApplyShadow();
    }

    void ApplyPillBackground()
    {
        ThemeProbe.Tint(pill, VisualElement.BackgroundColorProperty, FabBackgroundColor, ShinyThemeKeys.Color.Primary);
        this.ApplyPillMaterial();
    }

    static readonly BindableProperty ThemeControlRecipeProperty = BindableProperty.Create(
        "ThemeControlRecipe", typeof(MaterialRecipe), typeof(FabMenuItem), null,
        propertyChanged: (b, _, _) => ((FabMenuItem)b).ApplyPillMaterial());

    /// <summary>
    /// Puts the pill on glass when the theme's control material is glass.
    /// </summary>
    /// <remarks>
    /// <para>Not the theme's control recipe as it stands: that is a neutral wash, and a FAB action is a
    /// prominent one - Apple's own "tinted" glass. So the recipe is taken over with the pill's resolved
    /// primary as both the tint and the wash, which keeps the on-primary label readable and keeps the
    /// pill reading as an action rather than as chrome.</para>
    /// <para>An explicit <see cref="FabBackgroundColor"/> wins: the consumer chose a fill, so the pill
    /// stays a solid pill of that colour in every theme. Under a solid theme the material steps aside
    /// and the pill keeps its primary fill exactly as before.</para>
    /// </remarks>
    void ApplyPillMaterial()
    {
        var themed = this.GetValue(ThemeControlRecipeProperty) as MaterialRecipe;
        if (FabBackgroundColor is not null || themed is not { IsGlass: true } || pill.BackgroundColor is not { } primary)
        {
            ShinyMaterial.SetRecipe(pill, null);
            return;
        }

        ShinyMaterial.SetRecipe(pill, themed with
        {
            Style = GlassStyle.Tinted,
            Tint = primary.WithAlpha(0.55f),
            Background = primary.WithAlpha(0.45f),
            Reduced = primary.WithAlpha(1f),
            Interactive = true
        });
    }

    /// <summary>
    /// The theme's on-primary only contrasts with the theme's primary. A caller who picks their own
    /// fill and no text colour gets white, which is what a saturated action colour wants.
    /// </summary>
    void ApplyTextColor()
    {
        var explicitColor = TextColor ?? (FabBackgroundColor is null ? null : Colors.White);
        ThemeProbe.Tint(label, Label.TextColorProperty, explicitColor, ShinyThemeKeys.Color.OnPrimary);
    }

    void ApplyShadow()
    {
        if (HasShadow)
        {
            // The local null left by turning it off would outrank the token.
            pill.ClearValue(VisualElement.ShadowProperty);
            pill.SetDynamicResource(VisualElement.ShadowProperty, ShinyThemeKeys.Elevation.Level3);
        }
        else
            pill.Shadow = null;
    }
}
