using Microsoft.Maui.Controls.Shapes;
using Shiny.Maui.Controls;
using Shiny.Maui.Controls.Themes;
using Shiny.Maui.Controls.Toast;

namespace Sample.Features.Theming;

/// <summary>
/// Every shipped pack, one tap away, over a preview built from real Shiny controls: so switching
/// between Basic, Material and Glass shows colour, corners, type, depth and glass, not just swatches.
/// Below that, a theme can be built from a seed: variant, contrast, motion and the material per role.
/// </summary>
/// <remarks>
/// <para>Everything on the page reads the theme, including the page background and the text. The
/// glass stage sits over a full-bleed gradient with shapes and type in it, because glass over a plain
/// page reads as a frosted solid and shows nothing.</para>
/// <para>The page scrolls as one region, so there is never a scroller inside a scroller.</para>
/// </remarks>
public class ThemePlaygroundPage : ContentPage
{
    static readonly (string Name, Func<IShinyTheme> Create)[] Packs =
    [
        ("Basic", () => new BasicTheme()),
        ("Material", () => new MaterialTheme()),
        ("Glass", () => new GlassTheme()),
        ("Ocean", () => new OceanTheme()),
        ("Terminal", () => new TerminalTheme()),
        ("Aurora", () => new AuroraTheme()),
    ];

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

    readonly FlexLayout packRow = new() { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap, AutomationId = "pack-row" };
    readonly List<ShinyButton> packButtons = new();
    readonly Picker variantPicker = new() { Title = "Variant" };
    readonly Picker motionPicker = new() { Title = "Motion" };
    readonly Microsoft.Maui.Controls.Slider contrastSlider = new() { Minimum = -1, Maximum = 1, Value = 0 };
    readonly Label contrastLabel;
    readonly Entry seedEntry = new() { Placeholder = "#RRGGBB", Text = "#6750A4" };
    readonly Switch darkSwitch = new();
    readonly Dictionary<MaterialRole, Picker> rolePickers = new();
    readonly Border motionDot = MotionDot();
    readonly Label status;

    public ThemePlaygroundPage()
    {
        this.Title = "Theme Playground";
        this.AutomationId = "ThemePlaygroundPage";
        this.SetDynamicResource(BackgroundColorProperty, ShinyThemeKeys.Color.Background);

        this.contrastLabel = Body("Contrast 0.00");
        this.status = Body("", muted: true);

        this.Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(20),
                Spacing = 24,
                Children =
                {
                    this.BuildPackPicker(),
                    BuildStage(),
                    BuildControls(),
                    Section("Colour roles", BuildSwatches()),
                    this.BuildSchemeBuilder()
                }
            }
        };
    }


    // ---------------------------------------------------------------- packs

    View BuildPackPicker()
    {
        // Wrapping buttons rather than a segmented group: six packs never fit across a phone, and a
        // horizontal scroller hid half of them.
        var current = ShinyThemeManager.CurrentTheme?.Name ?? "Basic";
        foreach (var (name, create) in Packs)
        {
            var button = new ShinyButton
            {
                Text = name,
                Margin = new Thickness(0, 0, 8, 8),
                AutomationId = $"pack-{name.ToLowerInvariant()}"
            };
            button.Clicked += (_, _) =>
            {
                ShinyThemeManager.SetTheme(create());
                this.MarkPack(name);
                this.status.Text = $"Applied the {name} pack.";
            };
            this.packButtons.Add(button);
            this.packRow.Children.Add(button);
        }
        this.MarkPack(current);

        this.darkSwitch.IsToggled = Application.Current?.RequestedTheme == AppTheme.Dark;
        this.darkSwitch.Toggled += (_, e) =>
        {
            if (Application.Current is { } app)
                app.UserAppTheme = e.Value ? AppTheme.Dark : AppTheme.Light;
        };

        return new VerticalStackLayout
        {
            Spacing = 12,
            Children =
            {
                Heading("Theme pack"),
                Body("Pick a pack. Everything on this page, including the page itself, is drawn from it.", muted: true),
                this.packRow,
                new HorizontalStackLayout
                {
                    Spacing = 10,
                    Children = { Body("Dark", vertical: true), this.darkSwitch }
                }
            }
        };
    }


    /// <summary>The selected pack is a filled button, the rest are outlined.</summary>
    void MarkPack(string name)
    {
        foreach (var button in this.packButtons)
            button.Appearance = button.Text == name ? ButtonAppearance.Filled : ButtonAppearance.Outlined;
    }


    // ---------------------------------------------------------------- the glass stage

    /// <summary>
    /// One surface per material role over a busy, colourful backdrop: solid themes paint solids on it,
    /// Material paints tonal surfaces, Glass blurs and refracts what is behind.
    /// </summary>
    static View BuildStage()
    {
        // Drawn rather than built from layouts: a gradient Background and a clipping Border both depend
        // on the head (the AppKit head draws neither), while a GraphicsView paints the same everywhere.
        var backdrop = new GraphicsView { Drawable = new StageBackdrop(), InputTransparent = true };

        // Card: title, body and the three main button appearances.
        var card = Surface(MaterialRole.Card, ShinyThemeKeys.Shape.CornerLargeRadius, new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                Heading("Card"),
                Body("Surfaces take their material from the theme: solid, tonal or glass."),
                new HorizontalStackLayout
                {
                    Spacing = 8,
                    Children =
                    {
                        new ShinyButton { Text = "Filled" },
                        new ShinyButton { Text = "Tonal", Appearance = ButtonAppearance.Tonal },
                        new ShinyButton { Text = "Outlined", Appearance = ButtonAppearance.Outlined }
                    }
                }
            }
        });

        var sheet = Surface(MaterialRole.Sheet, ShinyThemeKeys.Shape.CornerExtraLargeRadius, new VerticalStackLayout
        {
            Spacing = 4,
            Children = { Heading("Sheet"), Body("Panels, dialogs") }
        });

        var popover = Surface(MaterialRole.Popover, ShinyThemeKeys.Shape.CornerMediumRadius, new VerticalStackLayout
        {
            Spacing = 4,
            Children = { Heading("Popover"), Body("Menus, tooltips, toasts") }
        });

        var chips = new ChipGroup { ItemsSource = new[] { "Today", "Week", "Month" }, SelectedItem = "Week" };

        var middle = new Grid { ColumnDefinitions = { new(GridLength.Star), new(GridLength.Star) }, ColumnSpacing = 12 };
        middle.Add(sheet, 0, 0);
        middle.Add(popover, 1, 0);

        var bar = Surface(MaterialRole.Bar, ShinyThemeKeys.Shape.CornerFullRadius, BarItems());
        bar.VerticalOptions = LayoutOptions.End;
        bar.Margin = new Thickness(20, 0, 20, 16);

        var foreground = new VerticalStackLayout
        {
            Padding = new Thickness(20),
            Spacing = 14,
            Children = { card, middle, chips }
        };

        var stage = new Grid { Children = { backdrop, foreground, bar } };

        var frame = new Border
        {
            HeightRequest = 470,
            StrokeThickness = 0,
            StrokeShape = Corner(ShinyThemeKeys.Shape.CornerExtraLargeRadius),
            Content = stage
        };

        return new VerticalStackLayout
        {
            Spacing = 12,
            Children = { Heading("Surfaces"), frame }
        };
    }


    static View BarItems()
    {
        var grid = new Grid { ColumnDefinitions = { new(GridLength.Star), new(GridLength.Star), new(GridLength.Star), new(GridLength.Star) } };
        string[] items = ["Home", "Search", "Library", "Profile"];
        for (var i = 0; i < items.Length; i++)
        {
            var label = Body(items[i]);
            label.HorizontalOptions = LayoutOptions.Center;
            if (i == 0)
            {
                label.SetDynamicResource(Label.TextColorProperty, ShinyThemeKeys.Color.Primary);
                label.FontAttributes = FontAttributes.Bold;
            }
            grid.Add(label, i, 0);
        }
        return grid;
    }


    /// <summary>A busy, colourful backdrop so glass has something to blur and bend.</summary>
    sealed class StageBackdrop : IDrawable
    {
        public void Draw(ICanvas canvas, RectF rect)
        {
            canvas.SaveState();
            var clip = new PathF();
            clip.AppendRoundedRectangle(rect, 28);
            canvas.ClipPath(clip);

            var paint = new LinearGradientPaint
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1),
                GradientStops =
                [
                    new PaintGradientStop(0f, Color.FromArgb("#FF5F6D")),
                    new PaintGradientStop(0.35f, Color.FromArgb("#FFC371")),
                    new PaintGradientStop(0.7f, Color.FromArgb("#2BC0E4")),
                    new PaintGradientStop(1f, Color.FromArgb("#7F00FF"))
                ]
            };
            canvas.SetFillPaint(paint, rect);
            canvas.FillRectangle(rect);

            Circle(canvas, "#B3FFFFFF", rect.Left + 40, rect.Top + 30, 110);
            Circle(canvas, "#CC00E5A0", rect.Right - 60, rect.Bottom - 40, 140);
            Circle(canvas, "#D91E1B4B", rect.Right - 160, rect.Top + 150, 80);
            Circle(canvas, "#E6FDE047", rect.Left + 120, rect.Bottom - 110, 60);

            canvas.FontColor = Color.FromArgb("#40FFFFFF");
            canvas.Font = Microsoft.Maui.Graphics.Font.DefaultBold;
            canvas.FontSize = 120;
            canvas.DrawString("SHINY", rect, HorizontalAlignment.Center, VerticalAlignment.Center);

            for (var x = rect.Left + 24f; x < rect.Right; x += 48f)
            {
                canvas.StrokeColor = Color.FromArgb("#33FFFFFF");
                canvas.StrokeSize = 2;
                canvas.DrawLine(x, rect.Top, x - 120, rect.Bottom);
            }

            canvas.RestoreState();
        }

        static void Circle(ICanvas canvas, string color, float x, float y, float r)
        {
            canvas.FillColor = Color.FromArgb(color);
            canvas.FillCircle(x, y, r);
        }
    }


    static Border Surface(MaterialRole role, string radiusKey, View content)
    {
        var border = new Border
        {
            Padding = new Thickness(16, 12),
            StrokeThickness = 0,
            StrokeShape = Corner(radiusKey),
            Content = content
        };
        ShinyMaterial.SetRole(border, role);
        return border;
    }


    // ---------------------------------------------------------------- controls

    /// <summary>Real controls on the page background: buttons, a segmented group, chips, slider, progress, pills.</summary>
    static View BuildControls()
    {
        var appearances = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
        foreach (var appearance in Enum.GetValues<ButtonAppearance>())
            appearances.Children.Add(new ShinyButton { Text = appearance.ToString(), Appearance = appearance, Margin = new Thickness(0, 0, 8, 8) });

        var types = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
        foreach (var type in new[] { ButtonType.Secondary, ButtonType.Success, ButtonType.Warning, ButtonType.Critical })
            types.Children.Add(new ShinyButton { Text = type.ToString(), Type = type, Appearance = ButtonAppearance.Tonal, Margin = new Thickness(0, 0, 8, 8) });

        var segmented = new ButtonGroup { SelectionMode = ButtonGroupSelectionMode.Single, SelectedIndex = 1, HorizontalOptions = LayoutOptions.Start };
        foreach (var text in new[] { "Day", "Week", "Month", "Year" })
            segmented.Children.Add(new ShinyButton { Text = text });

        var filters = new ChipGroup
        {
            ItemsSource = new[] { "Photos", "Videos", "Documents", "Music" },
            SelectionMode = ChipSelectionMode.Multiple
        };

        var pills = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
        foreach (var type in new[] { PillType.Success, PillType.Info, PillType.Warning, PillType.Caution, PillType.Critical })
            pills.Children.Add(new PillView { Text = type.ToString(), Type = type, Margin = new Thickness(0, 0, 8, 8) });

        var toast = new ShinyButton { Text = "Show a toast", Appearance = ButtonAppearance.Outlined, HorizontalOptions = LayoutOptions.Start };
        toast.Clicked += async (_, _) =>
        {
            var toaster = IPlatformApplication.Current?.Services.GetService<IToaster>();
            if (toaster is not null)
                await toaster.ShowAsync("Toasts use the popover material");
        };

        return new VerticalStackLayout
        {
            Spacing = 14,
            Children =
            {
                Heading("Controls"),
                appearances,
                types,
                segmented,
                filters,
                new Shiny.Maui.Controls.Slider { Value = 40 },
                new Shiny.Maui.Controls.ProgressBar { Value = 65 },
                pills,
                toast
            }
        };
    }


    /// <summary>The colour roles, so a variant or contrast change is visible at a glance.</summary>
    static View BuildSwatches()
    {
        (string Role, string Ink)[] roles =
        [
            ("Primary", "OnPrimary"), ("PrimaryContainer", "OnPrimaryContainer"),
            ("Secondary", "OnSecondary"), ("SecondaryContainer", "OnSecondaryContainer"),
            ("Tertiary", "OnTertiary"), ("TertiaryContainer", "OnTertiaryContainer"),
            ("Surface", "OnSurface"), ("SurfaceDim", "OnSurface"), ("SurfaceBright", "OnSurface"),
            ("SurfaceContainerHighest", "OnSurface"), ("PrimaryFixed", "OnPrimaryFixed"), ("PrimaryFixedDim", "OnPrimaryFixedVariant"),
            ("Error", "OnError"), ("Success", "OnSuccess"), ("Warning", "OnWarning"), ("Info", "OnInfo")
        ];

        var flex = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
        foreach (var (role, ink) in roles)
        {
            var text = new Label { Text = role, FontSize = 10, Margin = new Thickness(8, 6), LineBreakMode = LineBreakMode.TailTruncation };
            text.SetDynamicResource(Label.TextColorProperty, $"Shiny.Color.{ink}");

            var chip = new Border
            {
                WidthRequest = 120,
                HeightRequest = 48,
                Margin = new Thickness(0, 0, 8, 8),
                StrokeThickness = 0,
                StrokeShape = Corner(ShinyThemeKeys.Shape.CornerSmallRadius),
                Content = text
            };
            chip.SetDynamicResource(BackgroundColorProperty, $"Shiny.Color.{role}");
            flex.Children.Add(chip);
        }

        return flex;
    }


    // ---------------------------------------------------------------- build from a seed

    View BuildSchemeBuilder()
    {
        foreach (var v in Enum.GetNames<SchemeVariant>())
            this.variantPicker.Items.Add(v);
        this.variantPicker.SelectedIndex = 0;

        foreach (var m in Enum.GetNames<MotionScheme>())
            this.motionPicker.Items.Add(m);
        this.motionPicker.SelectedIndex = 1;

        this.contrastSlider.ValueChanged += (_, e) => this.contrastLabel.Text = $"Contrast {e.NewValue:0.00}";

        var seedRow = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
        foreach (var (name, color) in Seeds)
        {
            var swatch = new ShinyButton
            {
                Text = name,
                ButtonBackgroundColor = color,
                TextColor = Colors.White,
                Margin = new Thickness(0, 0, 8, 8),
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
            roleGrid.Add(Body(role.ToString(), vertical: true), 0, i);
            roleGrid.Add(picker, 1, i);
        }

        var apply = new ShinyButton { Text = "Apply seeded theme", AutomationId = "playground-apply", HorizontalOptions = LayoutOptions.Start };
        apply.Clicked += (_, _) => this.Apply();

        var play = new ShinyButton { Text = "Play spatial spring", Appearance = ButtonAppearance.Tonal };
        play.Clicked += (_, _) => this.PlaySpring();

        return new VerticalStackLayout
        {
            Spacing = 12,
            Children =
            {
                Heading("Build from a seed"),
                Body("Solve a Material 3 scheme from one colour, then choose a variant, contrast, motion and the material of each surface.", muted: true),
                seedRow,
                this.seedEntry,
                Body("Variant", muted: true),
                this.variantPicker,
                this.contrastLabel,
                this.contrastSlider,
                Body("Materials", muted: true),
                roleGrid,
                Body("Motion", muted: true),
                this.motionPicker,
                new HorizontalStackLayout { Spacing = 12, Children = { play, this.motionDot } },
                apply,
                this.status
            }
        };
    }


    static Border MotionDot()
    {
        var dot = new Border
        {
            WidthRequest = 36,
            HeightRequest = 36,
            HorizontalOptions = LayoutOptions.Start,
            StrokeThickness = 0,
            StrokeShape = new Ellipse()
        };
        dot.SetDynamicResource(BackgroundColorProperty, ShinyThemeKeys.Color.Primary);
        return dot;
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
        this.MarkPack("");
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


    // ---------------------------------------------------------------- themed text

    static View Section(string title, View content) => new VerticalStackLayout { Spacing = 12, Children = { Heading(title), content } };

    static Label Heading(string text)
    {
        var label = new Label { Text = text };
        label.SetDynamicResource(Label.FontSizeProperty, ShinyThemeKeys.Type.TitleMediumSize);
        label.SetDynamicResource(Label.FontAttributesProperty, ShinyThemeKeys.Type.TitleMediumAttributes);
        label.SetDynamicResource(Label.FontFamilyProperty, ShinyThemeKeys.Type.FontFamilyDisplay);
        label.SetDynamicResource(Label.TextColorProperty, ShinyThemeKeys.Color.OnSurface);
        return label;
    }

    static Label Body(string text, bool muted = false, bool vertical = false)
    {
        var label = new Label { Text = text };
        if (vertical)
            label.VerticalOptions = LayoutOptions.Center;
        label.SetDynamicResource(Label.FontSizeProperty, ShinyThemeKeys.Type.BodyMediumSize);
        label.SetDynamicResource(Label.FontFamilyProperty, ShinyThemeKeys.Type.FontFamily);
        label.SetDynamicResource(Label.TextColorProperty, muted ? ShinyThemeKeys.Color.OnSurfaceVariant : ShinyThemeKeys.Color.OnSurface);
        return label;
    }

    static RoundRectangle Corner(string radiusKey)
    {
        var shape = new RoundRectangle();
        shape.SetDynamicResource(RoundRectangle.CornerRadiusProperty, radiusKey);
        return shape;
    }
}
