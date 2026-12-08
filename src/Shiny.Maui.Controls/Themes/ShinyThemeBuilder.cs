namespace Shiny.Maui.Controls.Themes;

/// <summary>
/// What a <see cref="ShinyTheme"/> says about itself. Handed to <see cref="ShinyTheme.Configure"/>;
/// everything has a default, so a theme states only the axes it wants to differ on.
/// </summary>
/// <remarks>
/// <para>The axes are the ones that give a theme a <em>personality</em> rather than a palette — corner
/// geometry, type, depth, density — because the neutral ramp barely changes between seeds and a
/// palette-only theme leaves most controls looking the same. The defaults are the Basic theme.</para>
/// <para>Named <c>ShinyThemeBuilder</c> rather than <c>ThemeTokens</c>: that name already belongs to
/// the internal helper controls use to bind tokens.</para>
/// </remarks>
public sealed class ShinyThemeBuilder
{
    internal ShinyThemeBuilder(Microsoft.Maui.Graphics.Color seed, SchemeVariant variant)
    {
        this.Scheme = new SchemeOptions { Seed = seed, Variant = variant };
    }

    /// <summary>Colour: seeds, variant, contrast and role overrides.</summary>
    public SchemeOptions Scheme { get; }

    /// <summary>Corner geometry.</summary>
    public ShapeOptions Shape { get; } = new();

    /// <summary>Typography.</summary>
    public TypeOptions Type { get; } = new();

    /// <summary>How depth is drawn.</summary>
    public ElevationOptions Elevation { get; } = new();

    /// <summary>Spacing and control metrics.</summary>
    public DensityOptions Density { get; } = new();

    /// <summary>The stroke-width ramp.</summary>
    public BorderOptions Border { get; } = new();

    /// <summary>State-layer opacities.</summary>
    public StateOptions State { get; } = new();

    /// <summary>Durations, easings and springs.</summary>
    public MotionOptions Motion { get; } = new();

    /// <summary>What each surface role is made of.</summary>
    public MaterialOptions Material { get; } = new();

    /// <summary>Per-component tokens, for controls that have been migrated to them.</summary>
    public ComponentOptions Component { get; } = new();
}


/// <summary>
/// Component tokens: a decision about one kind of control that should not move every control using
/// the same global role. Each defaults to the global role the control used before it was migrated.
/// </summary>
/// <remarks>
/// Corner values are corner <em>names</em> from <see cref="ShapeOptions.BaseCorners"/>
/// (<c>"CornerFull"</c>, <c>"CornerMedium"</c>…), so they still follow the theme's shape scale. Making
/// buttons capsules this way leaves cards and text fields on <c>CornerMedium</c> alone, which setting
/// <c>CornerMedium</c> to 9999 would not.
/// </remarks>
public sealed class ComponentOptions
{
    /// <summary>The corner of <c>ShinyButton</c> and <c>ButtonGroup</c>. Default <c>CornerMedium</c>.</summary>
    public string ButtonShape { get; set; } = "CornerMedium";

    /// <summary>The corner of chips (<c>ChipView</c>, <c>ChipGroup</c>). Default <c>CornerSmall</c>.</summary>
    public string ChipShape { get; set; } = "CornerSmall";
}


/// <summary>Colour options for a <see cref="ShinyTheme"/>.</summary>
public sealed class SchemeOptions
{
    readonly Dictionary<string, (Microsoft.Maui.Graphics.Color? Light, Microsoft.Maui.Graphics.Color? Dark)> overrides = new(StringComparer.Ordinal);

    /// <summary>The primary seed. Everything not pinned below derives from it.</summary>
    public required Microsoft.Maui.Graphics.Color Seed { get; set; }

    /// <summary>How the seed becomes palettes. Defaults to <see cref="SchemeVariant.TonalSpot"/>.</summary>
    public SchemeVariant Variant { get; set; } = SchemeVariant.TonalSpot;

    /// <summary>-1 (reduced) … 0 (standard) … 1 (high).</summary>
    public double Contrast { get; set; }

    /// <summary>
    /// Ignore the OS increase-contrast setting. By default the theme follows it by raising
    /// <see cref="Contrast"/> to at least 0.5; a theme that has been tuned by hand for one contrast
    /// level can pin it.
    /// </summary>
    public bool PinContrast { get; set; }

    /// <summary>Keep the seed's own chroma for the primary palette instead of the variant's.</summary>
    public bool PreservePrimaryChroma { get; set; }

    public Microsoft.Maui.Graphics.Color? Secondary { get; set; }
    public Microsoft.Maui.Graphics.Color? Tertiary { get; set; }
    public Microsoft.Maui.Graphics.Color? Neutral { get; set; }
    public Microsoft.Maui.Graphics.Color? NeutralVariant { get; set; }
    public Microsoft.Maui.Graphics.Color? Error { get; set; }
    public Microsoft.Maui.Graphics.Color? Success { get; set; }
    public Microsoft.Maui.Graphics.Color? Info { get; set; }
    public Microsoft.Maui.Graphics.Color? Warning { get; set; }
    public Microsoft.Maui.Graphics.Color? Caution { get; set; }
    public Microsoft.Maui.Graphics.Color? Critical { get; set; }

    /// <summary>
    /// States a role outright for one or both schemes, overriding what the seeds produce. The name is
    /// a <c>ShinyThemeKeys.Color</c> name, e.g. <c>"SurfaceContainer"</c>.
    /// </summary>
    /// <remarks>
    /// The override is taken as given: it is not contrast-checked. Use it for the handful of values a
    /// brand dictates, not to rebuild a scheme by hand.
    /// </remarks>
    public SchemeOptions Override(string role, Microsoft.Maui.Graphics.Color? light, Microsoft.Maui.Graphics.Color? dark)
    {
        if (!DynamicScheme.RoleNames.Contains(role))
            throw new ArgumentException($"'{role}' is not a colour role.", nameof(role));

        this.overrides[role] = (light, dark);
        return this;
    }

    internal Microsoft.Maui.Graphics.Color? OverrideFor(string role, bool dark)
        => this.overrides.TryGetValue(role, out var o) ? (dark ? o.Dark : o.Light) : null;

    internal SchemeSeeds ToSeeds() => new()
    {
        Primary = this.Seed,
        Secondary = this.Secondary,
        Tertiary = this.Tertiary,
        Neutral = this.Neutral,
        NeutralVariant = this.NeutralVariant,
        Error = this.Error,
        Success = this.Success,
        Info = this.Info,
        Warning = this.Warning,
        Caution = this.Caution,
        Critical = this.Critical,
        PreservePrimaryChroma = this.PreservePrimaryChroma
    };
}


/// <summary>Corner geometry options.</summary>
public sealed class ShapeOptions
{
    /// <summary>The base corner ramp (Material 3 + M3 Expressive), before <see cref="Scale"/>.</summary>
    public static IReadOnlyList<(string Name, double Value)> BaseCorners { get; } =
    [
        ("CornerNone", 0),
        ("CornerExtraSmall", 4),
        ("CornerSmall", 8),
        ("CornerMedium", 12),
        ("CornerLarge", 16),
        ("CornerLargeIncreased", 20),
        ("CornerExtraLarge", 28),
        ("CornerExtraLargeIncreased", 32),
        ("CornerExtraExtraLarge", 48),
        ("CornerFull", 9999),
    ];

    /// <summary>
    /// Multiplier on every corner. 0 is square (a terminal), 1 is Material 3, 1.75 is pillowy.
    /// <c>CornerFull</c> is a sentinel for "as round as it goes" and is never scaled.
    /// </summary>
    public double Scale { get; set; } = 1;

    /// <summary>Absolute corner values by name (<c>"CornerFull"</c> → 0 squares off pills too).</summary>
    public Dictionary<string, double> Corners { get; } = new(StringComparer.Ordinal);
}


/// <summary>Typography options.</summary>
public sealed class TypeOptions
{
    /// <summary>The Material 3 type scale: size, line height (px), weight, tracking (px).</summary>
    public static IReadOnlyList<(string Role, double Size, double LineHeight, int Weight, double Tracking)> BaseScale { get; } =
    [
        ("DisplayLarge", 57, 64, 400, -0.25),
        ("DisplayMedium", 45, 52, 400, 0),
        ("DisplaySmall", 36, 44, 400, 0),
        ("HeadlineLarge", 32, 40, 400, 0),
        ("HeadlineMedium", 28, 36, 400, 0),
        ("HeadlineSmall", 24, 32, 400, 0),
        ("TitleLarge", 22, 28, 400, 0),
        ("TitleMedium", 16, 24, 500, 0.15),
        ("TitleSmall", 14, 20, 500, 0.1),
        ("BodyLarge", 16, 24, 400, 0.5),
        ("BodyMedium", 14, 20, 400, 0.25),
        ("BodySmall", 12, 16, 400, 0.4),
        ("LabelLarge", 14, 20, 500, 0.1),
        ("LabelMedium", 12, 16, 500, 0.5),
        ("LabelSmall", 11, 16, 500, 0.5),
    ];

    /// <summary>
    /// The body font: a font alias the app registered with <c>ConfigureFonts</c>. Empty is the
    /// platform default; an unregistered alias also falls back to it, so the rest of the theme still
    /// applies.
    /// </summary>
    public string FontFamily { get; set; } = "";

    /// <summary>The display/headline font alias. Defaults to <see cref="FontFamily"/>.</summary>
    public string? DisplayFamily { get; set; }

    /// <summary>The monospace font alias.</summary>
    public string MonoFamily { get; set; } = "";

    /// <summary>Multiplier on every size.</summary>
    public double Scale { get; set; } = 1;

    /// <summary>Added to every role's weight (clamped 100–900). MAUI renders 600+ as <c>Bold</c>.</summary>
    public int WeightOffset { get; set; }

    /// <summary>Added to every role's tracking, in device-independent units.</summary>
    public double TrackingOffset { get; set; }

    /// <summary>Multiplier on every role's line height.</summary>
    public double LineHeightScale { get; set; } = 1;
}


/// <summary>How a theme draws depth.</summary>
public enum ElevationStyle
{
    /// <summary>Drop shadows.</summary>
    Shadow,

    /// <summary>Nothing floats.</summary>
    Flat,

    /// <summary>No shadow; character comes from the border tokens (a hairline ring on Blazor).</summary>
    Outline,

    /// <summary>A coloured halo in the scheme's primary.</summary>
    Glow,
}

/// <summary>What colour a theme's shadows are.</summary>
public enum ElevationTint
{
    /// <summary>The scheme's shadow colour (black).</summary>
    Shadow,

    /// <summary>The scheme's primary — Material's tonal shadow.</summary>
    Primary,
}

/// <summary>Elevation options.</summary>
public sealed class ElevationOptions
{
    public ElevationStyle Style { get; set; } = ElevationStyle.Shadow;

    /// <summary>How dark the shadow is (multiplies opacity).</summary>
    public double Intensity { get; set; } = 1;

    /// <summary>How large and diffuse the shadow is (multiplies offset and radius).</summary>
    /// <remarks>Separate from intensity: "big soft halo at low opacity" and "tight dark shadow" are different looks.</remarks>
    public double Softness { get; set; } = 1;

    public ElevationTint Tint { get; set; } = ElevationTint.Shadow;
}

/// <summary>Spacing and control-metric options.</summary>
public sealed class DensityOptions
{
    /// <summary>Multiplier on the spacing ramp and control metrics. The touch target is never scaled.</summary>
    public double Scale { get; set; } = 1;

    public double? ControlHeight { get; set; }
    public double? ControlHeightSmall { get; set; }
    public double? RowHeight { get; set; }
}

/// <summary>The stroke-width ramp.</summary>
public sealed class BorderOptions
{
    public double Thin { get; set; } = 1;
    public double Medium { get; set; } = 2;
    public double Thick { get; set; } = 4;
}

/// <summary>State-layer opacities.</summary>
public sealed class StateOptions
{
    public double Hover { get; set; } = 0.08;
    public double Focus { get; set; } = 0.10;
    public double Pressed { get; set; } = 0.10;
    public double Dragged { get; set; } = 0.16;
}

/// <summary>Motion options.</summary>
public sealed class MotionOptions
{
    /// <summary>Which spring table the spatial springs follow.</summary>
    public MotionScheme Scheme { get; set; } = MotionScheme.Standard;

    /// <summary>The glass press response.</summary>
    public SpringSpec GlassPress { get; set; } = new(500, 0.55);

    /// <summary>The glass morph (a shape melting into another, a menu growing from its button).</summary>
    public SpringSpec GlassMorph { get; set; } = new(300, 0.7);
}

/// <summary>Per-role materials.</summary>
public sealed class MaterialOptions
{
    public MaterialSpec Bar { get; set; } = MaterialSpec.Solid("SurfaceContainer");
    public MaterialSpec Sheet { get; set; } = MaterialSpec.Solid("SurfaceContainerLow");
    public MaterialSpec Popover { get; set; } = MaterialSpec.Solid("SurfaceContainer");
    public MaterialSpec Card { get; set; } = MaterialSpec.Solid("SurfaceContainerLowest");
    public MaterialSpec Control { get; set; } = MaterialSpec.Solid("SurfaceContainerHigh");
    public MaterialSpec Scrim { get; set; } = MaterialSpec.Dim();

    /// <summary>Sets every role except <see cref="Scrim"/> to the same spec.</summary>
    public void All(MaterialSpec spec)
    {
        this.Bar = spec;
        this.Sheet = spec;
        this.Popover = spec;
        this.Card = spec;
        this.Control = spec;
    }

    public MaterialSpec this[MaterialRole role]
    {
        get => role switch
        {
            MaterialRole.Bar => this.Bar,
            MaterialRole.Sheet => this.Sheet,
            MaterialRole.Popover => this.Popover,
            MaterialRole.Card => this.Card,
            MaterialRole.Control => this.Control,
            _ => this.Scrim
        };
        set
        {
            switch (role)
            {
                case MaterialRole.Bar: this.Bar = value; break;
                case MaterialRole.Sheet: this.Sheet = value; break;
                case MaterialRole.Popover: this.Popover = value; break;
                case MaterialRole.Card: this.Card = value; break;
                case MaterialRole.Control: this.Control = value; break;
                default: this.Scrim = value; break;
            }
        }
    }
}
