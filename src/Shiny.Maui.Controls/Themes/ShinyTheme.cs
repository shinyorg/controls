using Microsoft.Maui.Controls.Shapes;

namespace Shiny.Maui.Controls.Themes;

/// <summary>
/// A theme written in C#: a seed, a variant, and whatever personality <see cref="Configure"/> states.
/// The light and dark <see cref="ResourceDictionary"/>s are built from that at runtime, with every
/// key in <see cref="ShinyThemeKeys"/>.
/// </summary>
/// <remarks>
/// <para>This replaces the JSON-and-generator pipeline. A theme is one small class; the colour
/// scheme is solved by the HCT engine (<see cref="DynamicScheme"/>) when the dictionary is first asked
/// for, so a theme can be made from a seed chosen at runtime — <see cref="FromSeed"/>,
/// <see cref="FromSystemAccent"/> — exactly as easily as one shipped in a package.</para>
/// <para>Dictionaries are built per <em>environment</em> as well as per scheme: the effective contrast
/// level (the theme's own, raised by the OS increase-contrast setting unless pinned), reduce
/// transparency (glass recipes become their reduced solid) and reduce motion (springs collapse to the
/// effects-fast spring, durations to short1). <see cref="Light"/> and <see cref="Dark"/> return the
/// dictionary for the environment <see cref="ShinyThemeManager"/> currently reports, and each one is
/// built once and cached — so asking twice hands back the same instance, which is what lets the
/// manager tell "nothing changed" from "swap the dictionary".</para>
/// <para>A theme swap and a light/dark flip both work by replacing the merged dictionary, never by
/// mutating one in place: every brush and shadow in a new dictionary is a new object, which is what
/// Windows needs to repaint a Brush-typed property (see <c>ThemeSwapNewBrushTests</c>).</para>
/// </remarks>
public abstract class ShinyTheme : IShinyTheme
{
    readonly object gate = new();
    readonly Dictionary<(bool Dark, double Contrast, bool ReduceTransparency, bool ReduceMotion), ResourceDictionary> built = new();
    readonly Microsoft.Maui.Graphics.Color seed;
    readonly SchemeVariant variant;
    ShinyThemeBuilder? options;

    /// <param name="name">Display name, e.g. "Ocean".</param>
    /// <param name="seed">The primary seed colour.</param>
    /// <param name="variant">How the seed becomes palettes.</param>
    protected ShinyTheme(string name, Microsoft.Maui.Graphics.Color seed, SchemeVariant variant = SchemeVariant.TonalSpot)
    {
        this.Name = name;
        this.seed = seed;
        this.variant = variant;
    }

    /// <inheritdoc />
    public string Name { get; }

    /// <inheritdoc />
    public ResourceDictionary Light => this.GetDictionary(false);

    /// <inheritdoc />
    public ResourceDictionary Dark => this.GetDictionary(true);

    /// <summary>
    /// The theme's configured options. Built on first use by calling <see cref="Configure"/> once;
    /// treat it as read-only afterwards — changing it does not rebuild dictionaries already handed out.
    /// </summary>
    public ShinyThemeBuilder Options
    {
        get
        {
            lock (this.gate)
            {
                if (this.options is null)
                {
                    var builder = new ShinyThemeBuilder(this.seed, this.variant);
                    this.Configure(builder);
                    this.options = builder;
                }

                return this.options;
            }
        }
    }

    /// <summary>States the theme's personality. Called once, the first time the theme is used.</summary>
    protected virtual void Configure(ShinyThemeBuilder theme)
    {
    }

    /// <summary>
    /// The contrast level the theme renders at in <paramref name="environment"/>: the app's override if
    /// it set one, else the theme's own, raised to the OS's level unless the theme pins it.
    /// </summary>
    public double EffectiveContrast(ShinyThemeEnvironment environment)
    {
        if (ShinyThemeManager.ContrastOverride is { } pinned)
            return Math.Clamp(pinned, -1, 1);

        var scheme = this.Options.Scheme;
        if (scheme.PinContrast)
            return Math.Clamp(scheme.Contrast, -1, 1);

        var level = scheme.Contrast;
        if (environment.IncreaseContrast)
            level = Math.Max(level, 0.5);

        level = Math.Max(level, environment.SystemContrastLevel);
        return Math.Clamp(level, -1, 1);
    }

    /// <summary>The colour scheme this theme resolves to.</summary>
    public DynamicScheme CreateScheme(bool dark, double contrastLevel)
    {
        var scheme = this.Options.Scheme;
        return new DynamicScheme(scheme.ToSeeds(), scheme.Variant, dark, contrastLevel);
    }

    /// <summary>The dictionary for the environment <see cref="ShinyThemeManager"/> currently reports.</summary>
    public ResourceDictionary GetDictionary(bool dark) => this.GetDictionary(dark, ShinyThemeManager.Environment);

    /// <summary>The dictionary for a given environment. Built once per distinct environment and cached.</summary>
    public ResourceDictionary GetDictionary(bool dark, ShinyThemeEnvironment environment)
    {
        var contrast = Math.Round(this.EffectiveContrast(environment), 3);
        var key = (dark, contrast, environment.ReduceTransparency, environment.ReduceMotion);

        lock (this.gate)
        {
            if (!this.built.TryGetValue(key, out var dictionary))
            {
                dictionary = ShinyThemeDictionary.Build(this.Options, this.CreateScheme(dark, contrast), environment);
                this.built[key] = dictionary;
            }

            return dictionary;
        }
    }

    /// <summary>
    /// A theme made from one colour at runtime — a user-picked accent, a brand colour from a server.
    /// </summary>
    /// <param name="seed">The primary seed.</param>
    /// <param name="variant">How the seed becomes palettes.</param>
    /// <param name="contrast">-1 … 1.</param>
    /// <param name="configure">Optional personality on top (shape, type, materials…).</param>
    /// <param name="name">Display name.</param>
    public static ShinyTheme FromSeed(
        Microsoft.Maui.Graphics.Color seed,
        SchemeVariant variant = SchemeVariant.TonalSpot,
        double contrast = 0,
        Action<ShinyThemeBuilder>? configure = null,
        string name = "Custom")
        => new SeedTheme(name, seed, variant, t =>
        {
            t.Scheme.Contrast = contrast;
            configure?.Invoke(t);
        });

    /// <summary>
    /// A theme seeded from the operating system's accent — dynamic colour.
    /// </summary>
    /// <remarks>
    /// <para><b>Android 12+</b>: Material You. The system's own five palettes (<c>system_accent1</c>,
    /// <c>accent2</c>, <c>accent3</c>, <c>neutral1</c>, <c>neutral2</c>) are read at tone 500 and pin the
    /// scheme's five palettes, so the result follows the wallpaper the way native apps do.</para>
    /// <para><b>Windows</b>: the user's accent colour (<c>UISettings.GetColorValue(UIColorType.Accent)</c>)
    /// seeds the scheme.</para>
    /// <para><b>iOS, Mac Catalyst, macOS, Linux</b>: iOS has no user-chosen accent colour an app can read
    /// (the tint is the app's own), and the core package has no AppKit or GTK build, so
    /// <paramref name="fallback"/> is used — the Basic blue when not given. The theme does not follow a
    /// later change to the accent by itself; build a new one and call
    /// <see cref="ShinyThemeManager.SetTheme"/> when the app is told the accent moved.</para>
    /// </remarks>
    public static ShinyTheme FromSystemAccent(
        SchemeVariant variant = SchemeVariant.TonalSpot,
        double contrast = 0,
        Microsoft.Maui.Graphics.Color? fallback = null,
        Action<ShinyThemeBuilder>? configure = null)
    {
        var accent = SystemAccent.Read();
        var seed = accent?.Primary ?? fallback ?? BasicTheme.Seed;
        return new SeedTheme("System", seed, variant, t =>
        {
            t.Scheme.Contrast = contrast;
            if (accent is { } palette)
            {
                // Android hands over whole palettes; pinning them keeps the system's own hues and
                // chroma instead of re-deriving them from one colour.
                t.Scheme.PreservePrimaryChroma = palette.Secondary is not null;
                t.Scheme.Secondary = palette.Secondary;
                t.Scheme.Tertiary = palette.Tertiary;
                t.Scheme.Neutral = palette.Neutral;
                t.Scheme.NeutralVariant = palette.NeutralVariant;
            }
            configure?.Invoke(t);
        });
    }

    sealed class SeedTheme(string name, Microsoft.Maui.Graphics.Color seed, SchemeVariant variant, Action<ShinyThemeBuilder> configure)
        : ShinyTheme(name, seed, variant)
    {
        protected override void Configure(ShinyThemeBuilder theme) => configure(theme);
    }
}


/// <summary>Turns a configured <see cref="ShinyThemeBuilder"/> and a solved scheme into a resource dictionary.</summary>
/// <remarks>
/// The personality maths is the old generator's, moved to runtime unchanged: corners scale (CornerFull
/// never does), sizes scale, weights offset and render Bold at 600+, spacing and control metrics scale
/// to whole pixels while the touch target never does, and the elevation style picks between drop
/// shadows, a primary glow, or nothing.
/// </remarks>
static class ShinyThemeDictionary
{
    static readonly (double OffsetX, double OffsetY, double Radius, double Opacity)[] ShadowLevels =
    [
        (0, 0, 0, 0),
        (0, 1, 3, 0.20),
        (0, 2, 6, 0.20),
        (0, 4, 8, 0.22),
        (0, 6, 12, 0.24),
        (0, 8, 16, 0.26),
    ];

    static readonly double[] SpacingRamp = [0, 4, 8, 12, 16, 24, 32, 48, 64];

    const double ControlHeight = 44;
    const double ControlHeightSmall = 32;
    const double RowHeight = 48;
    const double TouchTarget = 44;

    static double R(double v) => Math.Round(v, 4, MidpointRounding.ToEven);

    /// <summary>Layout metrics stay on whole pixels — subpixel padding just blurs edges.</summary>
    static double RPx(double v) => v == 0 ? 0 : Math.Max(1, Math.Round(v, MidpointRounding.AwayFromZero));

    static double G(double v) => Math.Round(v, 1, MidpointRounding.AwayFromZero);

    public static ResourceDictionary Build(ShinyThemeBuilder t, DynamicScheme scheme, ShinyThemeEnvironment environment)
    {
        var d = new ResourceDictionary();

        // ------------------------------------------------------------------ colour
        var colors = new Dictionary<string, Microsoft.Maui.Graphics.Color>(StringComparer.Ordinal);
        foreach (var role in DynamicScheme.RoleNames)
        {
            var color = t.Scheme.OverrideFor(role, scheme.IsDark) ?? scheme[role];
            colors[role] = color;
            d[$"Shiny.Color.{role}"] = color;
            d[$"Shiny.Brush.{role}"] = new SolidColorBrush(color);
        }

        // ------------------------------------------------------------------ shape
        foreach (var (name, value) in ShapeOptions.BaseCorners)
        {
            var radius = t.Shape.Corners.TryGetValue(name, out var fixedValue)
                ? fixedValue
                : value >= 9999 ? value : Math.Round(value * t.Shape.Scale, 1, MidpointRounding.AwayFromZero);

            d[$"Shiny.Shape.{name}"] = radius;
            d[$"Shiny.Shape.{name}Radius"] = new CornerRadius(radius);
        }

        // ------------------------------------------------------------------ component
        AddComponentCorner(d, ShinyThemeKeys.Component.ButtonContainerShape, t.Component.ButtonShape);
        AddComponentCorner(d, ShinyThemeKeys.Component.ChipContainerShape, t.Component.ChipShape);

        // ------------------------------------------------------------------ border / state
        d[ShinyThemeKeys.Border.Thin] = R(t.Border.Thin);
        d[ShinyThemeKeys.Border.Medium] = R(t.Border.Medium);
        d[ShinyThemeKeys.Border.Thick] = R(t.Border.Thick);

        d[ShinyThemeKeys.State.HoverOpacity] = R(t.State.Hover);
        d[ShinyThemeKeys.State.FocusOpacity] = R(t.State.Focus);
        d[ShinyThemeKeys.State.PressedOpacity] = R(t.State.Pressed);
        d[ShinyThemeKeys.State.DraggedOpacity] = R(t.State.Dragged);

        // ------------------------------------------------------------------ density / spacing
        var density = t.Density;
        d[ShinyThemeKeys.Density.Scale] = R(density.Scale);
        d[ShinyThemeKeys.Density.ControlHeight] = RPx(density.ControlHeight ?? ControlHeight * density.Scale);
        d[ShinyThemeKeys.Density.ControlHeightSmall] = RPx(density.ControlHeightSmall ?? ControlHeightSmall * density.Scale);
        d[ShinyThemeKeys.Density.RowHeight] = RPx(density.RowHeight ?? RowHeight * density.Scale);

        // Never scaled: shrinking the hit target below the platform minimum is an accessibility bug,
        // not a design choice, so a compact theme gets tighter paint but the same touchable area.
        d[ShinyThemeKeys.Density.TouchTarget] = TouchTarget;

        for (var i = 0; i < SpacingRamp.Length; i++)
            d[$"Shiny.Spacing.Space{i}"] = RPx(SpacingRamp[i] * density.Scale);

        // ------------------------------------------------------------------ type
        var type = t.Type;
        d[ShinyThemeKeys.Type.FontFamily] = type.FontFamily;
        d[ShinyThemeKeys.Type.FontFamilyDisplay] = type.DisplayFamily ?? type.FontFamily;
        d[ShinyThemeKeys.Type.FontFamilyMono] = type.MonoFamily;
        d[ShinyThemeKeys.Type.Scale] = R(type.Scale);

        foreach (var (role, size, lineHeight, weight, tracking) in TypeOptions.BaseScale)
        {
            var scaledSize = R(size * type.Scale);
            var w = Math.Clamp(weight + type.WeightOffset, 100, 900);
            var emphasized = Math.Max(w + 100, 500);

            d[$"Shiny.Type.{role}Size"] = scaledSize;
            d[$"Shiny.Type.{role}Attributes"] = w >= 600 ? FontAttributes.Bold : FontAttributes.None;
            d[$"Shiny.Type.{role}EmphasizedAttributes"] = emphasized >= 600 ? FontAttributes.Bold : FontAttributes.None;

            // MAUI's Label.LineHeight is a multiplier of the font size, not a length.
            d[$"Shiny.Type.{role}LineHeight"] = R(lineHeight * type.Scale * type.LineHeightScale / scaledSize);
            d[$"Shiny.Type.{role}CharacterSpacing"] = R(tracking + type.TrackingOffset);
        }

        // ------------------------------------------------------------------ elevation
        var elevation = t.Elevation;
        var primary = colors["Primary"];
        var shadow = colors["Shadow"];
        for (var level = 0; level < ShadowLevels.Length; level++)
            d[$"Shiny.Elevation.Level{level}"] = ShadowFor(level, elevation, primary, shadow);

        // ------------------------------------------------------------------ motion
        AddMotion(d, t.Motion, environment.ReduceMotion);

        // ------------------------------------------------------------------ materials
        foreach (var role in Enum.GetValues<MaterialRole>())
        {
            var recipe = t.Material[role].Resolve(r => colors[r]);
            if (environment.IncreaseContrast || scheme.ContrastLevel >= 0.5)
                recipe = recipe.ForIncreasedContrast();
            if (environment.ReduceTransparency)
                recipe = recipe.ForReducedTransparency();

            d[$"Shiny.Material.{role}"] = recipe;
            d[$"Shiny.Material.{role}Brush"] = new SolidColorBrush(recipe.SolidFill);
        }

        return d;
    }

    static void AddComponentCorner(ResourceDictionary d, string key, string cornerName)
    {
        var shapeKey = $"Shiny.Shape.{cornerName}";
        if (!d.TryGetValue(shapeKey, out var value) || value is not double radius)
            throw new InvalidOperationException($"'{cornerName}' is not a corner name. Use one of ShapeOptions.BaseCorners.");

        d[key] = radius;
        d[key + "Radius"] = new CornerRadius(radius);
    }

    /// <summary>
    /// One elevation level. Built fresh per dictionary: a <see cref="Shadow"/> is handed to every
    /// control that resolves the key, so it must never be shared across dictionaries (or mutated).
    /// </summary>
    static Shadow ShadowFor(int level, ElevationOptions e, Microsoft.Maui.Graphics.Color primary, Microsoft.Maui.Graphics.Color shadowColor)
    {
        var (ox, oy, radius, opacity) = ShadowLevels[level];

        // Flat and outline both mean "no drop shadow" on MAUI; outline themes get their character
        // from the border tokens instead, which controls apply to StrokeThickness.
        if (level == 0 || e.Style is ElevationStyle.Flat or ElevationStyle.Outline)
            return MakeShadow(shadowColor, 0, 0, 0, 0);

        if (e.Style == ElevationStyle.Glow)
        {
            var glowOpacity = Math.Round(Math.Clamp((0.18 + (level * 0.06)) * e.Intensity, 0, 1), 3, MidpointRounding.AwayFromZero);
            return MakeShadow(primary, 0, 0, G(level * 5 * e.Softness), glowOpacity);
        }

        return MakeShadow(
            e.Tint == ElevationTint.Primary ? primary : shadowColor,
            ox,
            G(oy * e.Softness),
            G(radius * e.Softness),
            Math.Round(Math.Clamp(opacity * e.Intensity, 0, 1), 3, MidpointRounding.AwayFromZero));
    }

    static Shadow MakeShadow(Microsoft.Maui.Graphics.Color color, double x, double y, double radius, double opacity) => new()
    {
        Brush = new SolidColorBrush(color),
        Offset = new Point(x, y),
        Radius = (float)radius,
        Opacity = (float)opacity
    };

    static void AddMotion(ResourceDictionary d, MotionOptions motion, bool reduceMotion)
    {
        double[][] durations =
        [
            [50, 100, 150, 200],
            [250, 300, 350, 400],
            [450, 500, 550, 600],
            [700, 800, 900, 1000],
        ];
        string[] groups = ["Short", "Medium", "Long", "ExtraLong"];

        for (var g = 0; g < groups.Length; g++)
        {
            for (var i = 0; i < 4; i++)
                d[$"Shiny.Motion.Duration{groups[g]}{i + 1}"] = reduceMotion ? durations[0][0] : durations[g][i];
        }

        d[ShinyThemeKeys.Motion.EasingStandard] = ShinyEasing.Standard;
        d[ShinyThemeKeys.Motion.EasingStandardAccelerate] = ShinyEasing.StandardAccelerate;
        d[ShinyThemeKeys.Motion.EasingStandardDecelerate] = ShinyEasing.StandardDecelerate;
        d[ShinyThemeKeys.Motion.EasingEmphasized] = ShinyEasing.Emphasized;
        d[ShinyThemeKeys.Motion.EasingEmphasizedAccelerate] = ShinyEasing.EmphasizedAccelerate;
        d[ShinyThemeKeys.Motion.EasingEmphasizedDecelerate] = ShinyEasing.EmphasizedDecelerate;

        var springs = MotionSprings.For(motion.Scheme);
        var effectsFast = springs.EffectsFast;

        SpringSpec S(SpringSpec spec) => reduceMotion ? effectsFast : spec;

        d[ShinyThemeKeys.Motion.SpringSpatialFast] = S(springs.SpatialFast);
        d[ShinyThemeKeys.Motion.SpringSpatialDefault] = S(springs.SpatialDefault);
        d[ShinyThemeKeys.Motion.SpringSpatialSlow] = S(springs.SpatialSlow);
        d[ShinyThemeKeys.Motion.SpringEffectsFast] = effectsFast;
        d[ShinyThemeKeys.Motion.SpringEffectsDefault] = S(springs.EffectsDefault);
        d[ShinyThemeKeys.Motion.SpringEffectsSlow] = S(springs.EffectsSlow);
        d[ShinyThemeKeys.Motion.SpringGlassPress] = S(motion.GlassPress);
        d[ShinyThemeKeys.Motion.SpringGlassMorph] = S(motion.GlassMorph);
    }
}


/// <summary>The M3 spring tokens for each <see cref="MotionScheme"/>.</summary>
/// <remarks>
/// Shared instances: a <see cref="SpringSpec"/> is immutable and caches its settle time, so handing the
/// same one to every dictionary costs nothing and computes each settle time once.
/// </remarks>
public sealed record MotionSprings(
    SpringSpec SpatialFast,
    SpringSpec SpatialDefault,
    SpringSpec SpatialSlow,
    SpringSpec EffectsFast,
    SpringSpec EffectsDefault,
    SpringSpec EffectsSlow)
{
    static readonly SpringSpec EffFast = new(3800, 1);
    static readonly SpringSpec EffDefault = new(1600, 1);
    static readonly SpringSpec EffSlow = new(800, 1);

    /// <summary>M3 standard: spatial 1400/700/300 at ζ 0.9; effects 3800/1600/800 at ζ 1.</summary>
    public static MotionSprings Standard { get; } = new(new(1400, 0.9), new(700, 0.9), new(300, 0.9), EffFast, EffDefault, EffSlow);

    /// <summary>M3 Expressive: spatial 800/0.6, 380/0.8, 200/0.8; effects as standard.</summary>
    public static MotionSprings Expressive { get; } = new(new(800, 0.6), new(380, 0.8), new(200, 0.8), EffFast, EffDefault, EffSlow);

    public static MotionSprings For(MotionScheme scheme) => scheme == MotionScheme.Expressive ? Expressive : Standard;
}
