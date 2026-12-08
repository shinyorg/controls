namespace Shiny.Blazor.Controls.Theming;

/// <summary>
/// A seed, a variant, light or dark and a contrast level, plus the palettes the variant derives from
/// the seed. Roles (<see cref="MaterialRoles"/>) resolve against it.
/// </summary>
sealed class DynamicScheme
{
    readonly Dictionary<string, double> tones = new(StringComparer.Ordinal);

    public DynamicScheme(Hct source, SchemeVariant variant, bool isDark, double contrastLevel)
    {
        this.Source = source;
        this.Variant = variant;
        this.IsDark = isDark;
        this.ContrastLevel = Math.Clamp(contrastLevel, -1.0, 1.0);

        (this.Primary, this.Secondary, this.Tertiary, this.Neutral, this.NeutralVariant) = Palettes(source, variant);
        this.Error = TonalPalette.FromHueAndChroma(25.0, 84.0);
    }

    public Hct Source { get; }
    public SchemeVariant Variant { get; }
    public bool IsDark { get; }
    public double ContrastLevel { get; }

    public TonalPalette Primary { get; }
    public TonalPalette Secondary { get; }
    public TonalPalette Tertiary { get; }
    public TonalPalette Neutral { get; }
    public TonalPalette NeutralVariant { get; }
    public TonalPalette Error { get; }

    public bool IsMonochrome => this.Variant == SchemeVariant.Monochrome;

    /// <summary>Fidelity and Content keep the seed itself as a container colour.</summary>
    public bool IsFidelity => this.Variant is SchemeVariant.Fidelity or SchemeVariant.Content;


    /// <summary>Tone resolution is recursive (a role asks its background), so it is memoised per scheme.</summary>
    public double ResolveTone(DynamicColor color, Func<double> compute)
    {
        if (this.tones.TryGetValue(color.Name, out var tone))
            return tone;

        tone = compute();
        this.tones[color.Name] = tone;
        return tone;
    }


    static (TonalPalette, TonalPalette, TonalPalette, TonalPalette, TonalPalette) Palettes(Hct source, SchemeVariant variant)
    {
        var hue = source.Hue;
        var chroma = source.Chroma;

        return variant switch
        {
            SchemeVariant.Neutral => (
                P(hue, 12), P(hue, 8), P(hue + 60, 16), P(hue, 2), P(hue, 2)),

            SchemeVariant.Vibrant => (
                P(hue, 200),
                P(Rotate(hue, VibrantHues, VibrantSecondaryRotations), 24),
                P(Rotate(hue, VibrantHues, VibrantTertiaryRotations), 32),
                P(hue, 10),
                P(hue, 12)),

            SchemeVariant.Expressive => (
                P(hue + 240, 40),
                P(Rotate(hue, ExpressiveHues, ExpressiveSecondaryRotations), 24),
                P(Rotate(hue, ExpressiveHues, ExpressiveTertiaryRotations), 32),
                P(hue + 15, 8),
                P(hue + 15, 12)),

            SchemeVariant.Fidelity => (
                P(hue, chroma),
                P(hue, Math.Max(chroma - 32.0, chroma * 0.5)),
                TonalPalette.FromHct(DislikeAnalyzer.FixIfDisliked(new TemperatureCache(source).GetComplement())),
                P(hue, chroma / 8.0),
                P(hue, chroma / 8.0 + 4.0)),

            SchemeVariant.Content => (
                P(hue, chroma),
                P(hue, Math.Max(chroma - 32.0, chroma * 0.5)),
                TonalPalette.FromHct(DislikeAnalyzer.FixIfDisliked(new TemperatureCache(source).GetAnalogousColors(3, 6)[2])),
                P(hue, chroma / 8.0),
                P(hue, chroma / 8.0 + 4.0)),

            SchemeVariant.Monochrome => (
                P(hue, 0), P(hue, 0), P(hue, 0), P(hue, 0), P(hue, 0)),

            SchemeVariant.Rainbow => (
                P(hue, 48), P(hue, 16), P(hue + 60, 24), P(hue, 0), P(hue, 0)),

            SchemeVariant.FruitSalad => (
                P(hue - 50, 48), P(hue - 50, 36), P(hue, 36), P(hue, 10), P(hue, 16)),

            _ => (
                P(hue, 36), P(hue, 16), P(hue + 60, 24), P(hue, 6), P(hue, 8))
        };
    }


    static TonalPalette P(double hue, double chroma) => TonalPalette.FromHueAndChroma(ColorMath.SanitizeDegrees(hue), chroma);


    // Hue-band rotation tables (Material Color Utilities' SchemeVibrant / SchemeExpressive).
    static readonly double[] VibrantHues = [0, 41, 61, 101, 131, 181, 251, 301, 360];
    static readonly double[] VibrantSecondaryRotations = [18, 15, 10, 12, 15, 18, 15, 12, 12];
    static readonly double[] VibrantTertiaryRotations = [35, 30, 20, 25, 30, 35, 30, 25, 25];
    static readonly double[] ExpressiveHues = [0, 21, 51, 121, 151, 191, 271, 321, 360];
    static readonly double[] ExpressiveSecondaryRotations = [45, 95, 45, 20, 45, 90, 45, 45, 45];
    static readonly double[] ExpressiveTertiaryRotations = [120, 120, 20, 45, 20, 15, 20, 120, 120];


    /// <summary>The source hue rotated by the amount its hue band calls for.</summary>
    public static double Rotate(double sourceHue, double[] hues, double[] rotations)
    {
        var hue = ColorMath.SanitizeDegrees(sourceHue);

        var band = Enumerable
            .Range(0, hues.Length - 1)
            .Where(i => hues[i] <= hue && hue < hues[i + 1])
            .Select(i => (int?)i)
            .FirstOrDefault();

        return band is { } index ? ColorMath.SanitizeDegrees(hue + rotations[index]) : hue;
    }
}
