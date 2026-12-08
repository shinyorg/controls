namespace Shiny.Maui.Controls.Themes;

/// <summary>
/// The seeds a <see cref="DynamicScheme"/> is built from. Only <see cref="Primary"/> is required.
/// </summary>
/// <remarks>
/// <para>Material 3 derives the whole scheme from one colour, and that is what a seed-only scheme
/// does. A brand rarely is one colour, though, so every other palette can be pinned to a seed of its
/// own; a pinned palette takes that seed's hue <em>and</em> chroma, the way Material Theme Builder
/// treats an overridden key colour.</para>
/// <para>The five status families (success, info, warning, caution, critical) are Shiny's, not M3's.
/// They have defaults chosen to read as their meaning in any scheme — status colours are not
/// re-hued by the variant, since a "Monochrome" warning that is no longer amber has stopped warning.</para>
/// </remarks>
public sealed record SchemeSeeds
{
    /// <summary>The source colour. Its hue (and, for some variants, chroma) drives the scheme.</summary>
    public required Microsoft.Maui.Graphics.Color Primary { get; init; }

    /// <summary>Pins the secondary palette to this colour's hue and chroma.</summary>
    public Microsoft.Maui.Graphics.Color? Secondary { get; init; }

    /// <summary>Pins the tertiary palette to this colour's hue and chroma.</summary>
    public Microsoft.Maui.Graphics.Color? Tertiary { get; init; }

    /// <summary>Pins the neutral palette (surfaces, on-surface ink).</summary>
    public Microsoft.Maui.Graphics.Color? Neutral { get; init; }

    /// <summary>Pins the neutral-variant palette (surface-variant, outlines).</summary>
    public Microsoft.Maui.Graphics.Color? NeutralVariant { get; init; }

    /// <summary>Pins the error palette. Defaults to M3's hue 25, chroma 84.</summary>
    public Microsoft.Maui.Graphics.Color? Error { get; init; }

    /// <summary>The success status family's seed.</summary>
    public Microsoft.Maui.Graphics.Color? Success { get; init; }

    /// <summary>The info status family's seed. Defaults to a blue.</summary>
    public Microsoft.Maui.Graphics.Color? Info { get; init; }

    /// <summary>The warning status family's seed.</summary>
    public Microsoft.Maui.Graphics.Color? Warning { get; init; }

    /// <summary>The caution status family's seed.</summary>
    public Microsoft.Maui.Graphics.Color? Caution { get; init; }

    /// <summary>The critical status family's seed. Defaults to the error seed.</summary>
    public Microsoft.Maui.Graphics.Color? Critical { get; init; }

    /// <summary>
    /// Keep the primary seed's own chroma instead of the variant's. The variant still decides the
    /// other palettes and the hue rotations. Use it to carry a brand colour through a TonalSpot
    /// scheme without it being muted to chroma 36.
    /// </summary>
    public bool PreservePrimaryChroma { get; init; }
}


/// <summary>
/// A Material 3 colour scheme, resolved: palettes from a seed and a <see cref="SchemeVariant"/>, and
/// every colour role solved for light or dark at a given contrast level.
/// </summary>
/// <remarks>
/// <para>A port of material-color-utilities' <c>DynamicScheme</c> and <c>MaterialDynamicColors</c>
/// (2021 spec, with the 2023 on-container tones). Each role is a <see cref="DynamicColor"/>: a palette,
/// a preferred tone, the background it is read against, a <see cref="ContrastCurve"/> it must clear
/// there, and for accent/container pairs a minimum tone gap that keeps the two visibly different.
/// The preferred tone is kept whenever it already meets the curve, so contrast 0 lands on the familiar
/// M3 tones and higher levels move roles only as far as they need to.</para>
/// <para>Shiny's status families are resolved with the same rules as M3's error family, so a success
/// badge at high contrast behaves exactly like an error one.</para>
/// </remarks>
public sealed class DynamicScheme
{
    static readonly Microsoft.Maui.Graphics.Color DefaultSuccess = Microsoft.Maui.Graphics.Color.FromRgb(0x16, 0xA3, 0x4A);
    static readonly Microsoft.Maui.Graphics.Color DefaultInfo = Microsoft.Maui.Graphics.Color.FromRgb(0x25, 0x63, 0xEB);
    static readonly Microsoft.Maui.Graphics.Color DefaultWarning = Microsoft.Maui.Graphics.Color.FromRgb(0xD9, 0x77, 0x06);
    static readonly Microsoft.Maui.Graphics.Color DefaultCaution = Microsoft.Maui.Graphics.Color.FromRgb(0xEA, 0x58, 0x0C);

    readonly Dictionary<string, double> toneCache = new(StringComparer.Ordinal);

    /// <summary>Builds a scheme from a single seed.</summary>
    public DynamicScheme(Microsoft.Maui.Graphics.Color seed, SchemeVariant variant, bool isDark, double contrastLevel = 0)
        : this(new SchemeSeeds { Primary = seed }, variant, isDark, contrastLevel)
    {
    }

    /// <summary>Builds a scheme from a primary seed and any pinned palettes.</summary>
    public DynamicScheme(SchemeSeeds seeds, SchemeVariant variant, bool isDark, double contrastLevel = 0)
    {
        this.Seeds = seeds;
        this.SourceColor = Hct.FromColor(seeds.Primary);
        this.Variant = variant;
        this.IsDark = isDark;
        this.ContrastLevel = Math.Clamp(contrastLevel, -1.0, 1.0);

        var (primary, secondary, tertiary, neutral, neutralVariant) = SchemeVariants.Palettes(this.SourceColor, variant);

        if (seeds.PreservePrimaryChroma)
            primary = TonalPalette.FromHueAndChroma(primary.Hue, this.SourceColor.Chroma);

        this.Primary = primary;
        this.Secondary = Pinned(seeds.Secondary) ?? secondary;
        this.Tertiary = Pinned(seeds.Tertiary) ?? tertiary;
        this.Neutral = Pinned(seeds.Neutral) ?? neutral;
        this.NeutralVariant = Pinned(seeds.NeutralVariant) ?? neutralVariant;
        this.Error = Pinned(seeds.Error) ?? TonalPalette.FromHueAndChroma(25.0, 84.0);

        this.Success = TonalPalette.FromColor(seeds.Success ?? DefaultSuccess);
        this.Info = TonalPalette.FromColor(seeds.Info ?? DefaultInfo);
        this.Warning = TonalPalette.FromColor(seeds.Warning ?? DefaultWarning);
        this.Caution = TonalPalette.FromColor(seeds.Caution ?? DefaultCaution);
        this.Critical = Pinned(seeds.Critical) ?? this.Error;
    }

    static TonalPalette? Pinned(Microsoft.Maui.Graphics.Color? seed) => seed is null ? null : TonalPalette.FromColor(seed);

    public SchemeSeeds Seeds { get; }
    public Hct SourceColor { get; }
    public SchemeVariant Variant { get; }
    public bool IsDark { get; }

    /// <summary>-1 (reduced) … 0 (standard) … 0.5 (medium) … 1 (high).</summary>
    public double ContrastLevel { get; }

    public TonalPalette Primary { get; }
    public TonalPalette Secondary { get; }
    public TonalPalette Tertiary { get; }
    public TonalPalette Neutral { get; }
    public TonalPalette NeutralVariant { get; }
    public TonalPalette Error { get; }
    public TonalPalette Success { get; }
    public TonalPalette Info { get; }
    public TonalPalette Warning { get; }
    public TonalPalette Caution { get; }
    public TonalPalette Critical { get; }

    /// <summary>Every role this scheme resolves, by its <c>ShinyThemeKeys.Color</c> name (e.g. <c>OnPrimaryContainer</c>).</summary>
    public static IReadOnlyList<string> RoleNames => MaterialDynamicColors.Names;

    /// <summary>The resolved colour of a role, by its <c>ShinyThemeKeys.Color</c> name.</summary>
    public Microsoft.Maui.Graphics.Color this[string role] => this.GetHct(role).ToColor();

    /// <summary>The resolved HCT of a role.</summary>
    public Hct GetHct(string role) => MaterialDynamicColors.Get(role).GetHct(this);

    /// <summary>Every role resolved to a colour.</summary>
    public IReadOnlyDictionary<string, Microsoft.Maui.Graphics.Color> Resolve()
        => MaterialDynamicColors.Names.ToDictionary(n => n, n => this[n], StringComparer.Ordinal);

    internal bool TryGetCachedTone(string name, out double tone) => this.toneCache.TryGetValue(name, out tone);

    internal void CacheTone(string name, double tone) => this.toneCache[name] = tone;
}
