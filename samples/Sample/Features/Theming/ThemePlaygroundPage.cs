using Microsoft.Maui.Controls.Shapes;
using Shiny.Maui.Controls;
using Shiny.Maui.Controls.Themes;

namespace Sample.Features.Theming;

/// <summary>
/// Builds a theme at runtime from a seed and applies it live: variant, contrast, motion scheme, the
/// material of each surface role, and light/dark. The preview surfaces sit over a photo so glass has
/// something to blur.
/// </summary>
/// <remarks>
/// The page scrolls as one region (the options and the preview are in the same ScrollView), so there is
/// never a scroller inside a scroller. Applying replaces the app's theme — the flyout's theme buttons
/// put a pack back.
/// </remarks>
public class ThemePlaygroundPage : ContentPage
{
    static readonly (string Name, Color Color)[] Seeds =
    [
        ("Baseline", Color.FromArgb("#6750A4")),
        ("Blue", Color.FromArgb("#2563EB")),
        ("Teal", Color.FromArgb("#0E7490")),
        ("Green", Color.FromArgb("#16A34A")),
        ("Amber", Color.FromArgb("#D97706")),
        ("Rose", Color.FromArgb("#E11D48")),
    ];

    static readonly MaterialRole[] EditableRoles = [MaterialRole.Bar, MaterialRole.Sheet, MaterialRole.Popover, MaterialRole.Card, MaterialRole.Control];

    readonly Picker variantPicker = new() { Title = "Variant" };
    readonly Picker motionPicker = new() { Title = "Motion" };
    readonly Microsoft.Maui.Controls.Slider contrastSlider = new() { Minimum = -1, Maximum = 1, Value = 0 };
    readonly Label contrastLabel = new();
    readonly Entry seedEntry = new() { Placeholder = "#RRGGBB", Text = "#6750A4" };
    readonly Switch darkSwitch = new();
    readonly Dictionary<MaterialRole, Picker> rolePickers = new();
    readonly Border motionDot;
    readonly Label status = new();

    static readonly (string Name, Func<IShinyTheme> Create)[] Packs =
    [
        ("Basic", () => new BasicTheme()),
        ("Ocean", () => new OceanTheme()),
        ("Material", () => new MaterialTheme()),
        ("Terminal", () => new TerminalTheme()),
        ("Aurora", () => new AuroraTheme()),
        ("Glass", () => new GlassTheme()),
    ];

    readonly List<Button> packButtons = new();


    /// <summary>
    /// The shipped packs, one tap each. The macOS head has no flyout footer to hold the theme
    /// buttons the phone heads have, so this row is how every head reaches every pack.
    /// </summary>
    View BuildPackRow()
    {
        var row = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
        foreach (var (name, create) in Packs)
        {
            var button = new Button
            {
                Text = name,
                Margin = new Thickness(0, 0, 6, 6),
                AutomationId = $"pack-{name.ToLowerInvariant()}"
            };
            button.Clicked += (_, _) =>
            {
                ShinyThemeManager.SetTheme(create());
                this.MarkPack(name);
                this.status.Text = $"Applied the {name} pack.";
            };
            this.packButtons.Add(button);
            row.Children.Add(button);
        }

        this.MarkPack(ShinyThemeManager.CurrentTheme?.Name ?? "Basic");
        return row;
    }


    void MarkPack(string name)
    {
        foreach (var button in this.packButtons)
        {
            var selected = button.Text == name;
            button.Opacity = selected ? 1 : 0.6;
            button.FontAttributes = selected ? FontAttributes.Bold : FontAttributes.None;
        }
    }


    public ThemePlaygroundPage()
    {
        this.Title = "Theme Playground";
        this.AutomationId = "ThemePlaygroundPage";

        foreach (var v in Enum.GetNames<SchemeVariant>())
            this.variantPicker.Items.Add(v);
        this.variantPicker.SelectedIndex = 0;

        foreach (var m in Enum.GetNames<MotionScheme>())
            this.motionPicker.Items.Add(m);
        this.motionPicker.SelectedIndex = 1;

        this.contrastSlider.ValueChanged += (_, e) => this.contrastLabel.Text = $"Contrast {e.NewValue:0.00}";
        this.contrastLabel.Text = "Contrast 0.00";

        this.darkSwitch.IsToggled = Application.Current?.RequestedTheme == AppTheme.Dark;
        this.darkSwitch.Toggled += (_, e) =>
        {
            if (Application.Current is { } app)
                app.UserAppTheme = e.Value ? AppTheme.Dark : AppTheme.Light;
        };

        var seedRow = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
        foreach (var (name, color) in Seeds)
        {
            var swatch = new Button
            {
                Text = name,
                BackgroundColor = color,
                TextColor = Colors.White,
                Margin = new Thickness(0, 0, 6, 6),
                AutomationId = $"seed-{name.ToLowerInvariant()}"
            };
            swatch.Clicked += (_, _) =>
            {
                this.seedEntry.Text = color.ToArgbHex();
                this.Apply();
            };
            seedRow.Children.Add(swatch);
        }

        var roleGrid = new Grid { ColumnDefinitions = { new(GridLength.Auto), new(GridLength.Star) }, ColumnSpacing = 12, RowSpacing = 4 };
        for (var i = 0; i < EditableRoles.Length; i++)
        {
            var role = EditableRoles[i];
            var picker = new Picker { AutomationId = $"material-{role.ToString().ToLowerInvariant()}" };
            picker.Items.Add("Solid");
            picker.Items.Add("Tonal");
            picker.Items.Add("Glass");
            picker.Items.Add("Glass (clear)");
            picker.SelectedIndex = 0;
            this.rolePickers[role] = picker;

            roleGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            var label = new Label { Text = role.ToString(), VerticalOptions = LayoutOptions.Center };
            roleGrid.Add(label, 0, i);
            roleGrid.Add(picker, 1, i);
        }

        var apply = new Button { Text = "Apply theme", AutomationId = "playground-apply" };
        apply.Clicked += (_, _) => this.Apply();

        this.motionDot = new Border
        {
            WidthRequest = 36,
            HeightRequest = 36,
            HorizontalOptions = LayoutOptions.Start,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 18 }
        };
        this.motionDot.SetDynamicResource(BackgroundColorProperty, ShinyThemeKeys.Color.Primary);
        var play = new Button { Text = "Play spatial spring" };
        play.Clicked += (_, _) => this.PlaySpring();

        var options = new VerticalStackLayout
        {
            Spacing = 12,
            Children =
            {
                Header("Theme pack"),
                this.BuildPackRow(),
                Header("Seed"),
                seedRow,
                new Grid
                {
                    ColumnDefinitions = { new(GridLength.Star), new(GridLength.Auto) },
                    ColumnSpacing = 8,
                    Children = { this.seedEntry }
                },
                Header("Scheme"),
                this.variantPicker,
                this.contrastLabel,
                this.contrastSlider,
                new HorizontalStackLayout { Spacing = 8, Children = { new Label { Text = "Dark", VerticalOptions = LayoutOptions.Center }, this.darkSwitch } },
                Header("Materials"),
                roleGrid,
                Header("Motion"),
                this.motionPicker,
                new HorizontalStackLayout { Spacing = 12, Children = { play, this.motionDot } },
                apply,
                this.status
            }
        };

        this.Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(16),
                Spacing = 20,
                Children = { BuildPreview(), BuildSwatches(), options }
            }
        };
    }

    static Label Header(string text)
    {
        var label = new Label { Text = text, FontAttributes = FontAttributes.Bold };
        label.SetDynamicResource(Label.FontSizeProperty, ShinyThemeKeys.Type.TitleMediumSize);
        return label;
    }

    static RoundRectangle Corner(string radiusKey)
    {
        var shape = new RoundRectangle();
        shape.SetDynamicResource(RoundRectangle.CornerRadiusProperty, radiusKey);
        return shape;
    }

    /// <summary>One surface per role, over a photo so glass has a backdrop to blur.</summary>
    static View BuildPreview()
    {
        var bar = Surface(MaterialRole.Bar, "Bar", 999);
        bar.VerticalOptions = LayoutOptions.End;
        bar.Margin = new Thickness(16, 0, 16, 12);

        var card = Surface(MaterialRole.Card, "Card", 16);
        var sheet = Surface(MaterialRole.Sheet, "Sheet", 28);
        var popover = Surface(MaterialRole.Popover, "Popover", 12);
        var control = Surface(MaterialRole.Control, "Control", 999);
        control.HorizontalOptions = LayoutOptions.Start;

        var stack = new VerticalStackLayout
        {
            Padding = new Thickness(16),
            Spacing = 10,
            Children = { card, new Grid { ColumnDefinitions = { new(GridLength.Star), new(GridLength.Star) }, ColumnSpacing = 10, Children = { sheet, popover } }, control }
        };
        Grid.SetColumn(popover, 1);

        return new Border
        {
            HeightRequest = 380,
            StrokeThickness = 0,
            StrokeShape = Corner(ShinyThemeKeys.Shape.CornerExtraLargeRadius),
            Content = new Grid
            {
                Children =
                {
                    new Image { Source = "https://picsum.photos/seed/shiny-glass/900/900", Aspect = Aspect.AspectFill },
                    stack,
                    bar
                }
            }
        };
    }

    static Border Surface(MaterialRole role, string text, double radius)
    {
        var label = new Label { Text = text, HorizontalOptions = LayoutOptions.Center };
        label.SetDynamicResource(Label.TextColorProperty, ShinyThemeKeys.Color.OnSurface);

        var border = new Border
        {
            Padding = new Thickness(16, 12),
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = radius },
            Content = label
        };
        ShinyMaterial.SetRole(border, role);
        return border;
    }

    /// <summary>The colour roles, so a variant or contrast change is visible at a glance.</summary>
    static View BuildSwatches()
    {
        string[] roles =
        [
            "Primary", "PrimaryContainer", "Secondary", "SecondaryContainer", "Tertiary", "TertiaryContainer",
            "Surface", "SurfaceDim", "SurfaceBright", "SurfaceContainerHighest", "PrimaryFixed", "PrimaryFixedDim",
            "Error", "Success", "Warning", "Info"
        ];

        var flex = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
        foreach (var role in roles)
        {
            var chip = new Border
            {
                WidthRequest = 96,
                HeightRequest = 44,
                Margin = new Thickness(0, 0, 6, 6),
                StrokeThickness = 0,
                StrokeShape = Corner(ShinyThemeKeys.Shape.CornerSmallRadius),
                Content = new Label { Text = role, FontSize = 9, Margin = new Thickness(6, 4), LineBreakMode = LineBreakMode.TailTruncation }
            };
            chip.SetDynamicResource(BackgroundColorProperty, $"Shiny.Color.{role}");
            flex.Children.Add(chip);
        }

        return flex;
    }

    void Apply()
    {
        Color seed;
        try
        {
            seed = Color.FromArgb(this.seedEntry.Text ?? "#6750A4");
        }
        catch (Exception)
        {
            this.status.Text = "That is not a colour - use #RRGGBB.";
            return;
        }

        var variant = Enum.Parse<SchemeVariant>(this.variantPicker.Items[Math.Max(0, this.variantPicker.SelectedIndex)]);
        var motion = Enum.Parse<MotionScheme>(this.motionPicker.Items[Math.Max(0, this.motionPicker.SelectedIndex)]);
        var contrast = Math.Round(this.contrastSlider.Value, 2);
        var picks = this.rolePickers.ToDictionary(p => p.Key, p => p.Value.SelectedIndex);

        var theme = ShinyTheme.FromSeed(seed, variant, contrast, t =>
        {
            t.Motion.Scheme = motion;
            foreach (var (role, index) in picks)
                t.Material[role] = SpecFor(role, index, t.Material[role]);

            // A tinted control on glass stays readable; buttons as capsules show the component token.
            if (picks[MaterialRole.Control] >= 2)
                t.Component.ButtonShape = "CornerFull";
        }, name: "Playground");

        ShinyThemeManager.SetTheme(theme);
        this.status.Text = $"Applied {variant} at contrast {contrast:0.00} (effective {theme.EffectiveContrast(ShinyThemeManager.Environment):0.00}).";
    }

    static MaterialSpec SpecFor(MaterialRole role, int index, MaterialSpec current) => index switch
    {
        1 => MaterialSpec.Tonal(current.BackgroundRole),
        2 => MaterialSpec.Glass(GlassStyle.Regular) with { Interactive = role is MaterialRole.Control or MaterialRole.Bar, ShadowLevel = role == MaterialRole.Sheet ? 2 : 0 },
        3 => MaterialSpec.Glass(GlassStyle.Clear),
        _ => current.Kind == MaterialKind.Solid ? current : MaterialSpec.Solid(current.BackgroundRole)
    };

    void PlaySpring()
    {
        var key = ShinyThemeKeys.Motion.SpringSpatialDefault;
        var spring = Application.Current?.Resources.TryGetValue(key, out var value) == true ? value as SpringSpec : null;
        spring ??= MotionSprings.Standard.SpatialDefault;

        this.motionDot.AbortAnimation("PlaygroundSpring");
        this.motionDot.TranslationX = 0;
        var easing = spring.ToEasing();
        this.motionDot.Animate("PlaygroundSpring", t => this.motionDot.TranslationX = 160 * t, length: spring.DurationMilliseconds, easing: easing);
        this.status.Text = $"{spring}";
    }
}
