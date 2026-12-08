namespace Shiny.Maui.Controls.Themes;

/// <summary>
/// How a scheme turns one seed colour into its five palettes — the Material 3 scheme variants.
/// </summary>
/// <remarks>
/// The variant decides the hue and chroma of each palette; the roles then pick the same tones from
/// those palettes whatever the variant (Fidelity, Content and Monochrome adjust a few). So a variant
/// changes a theme's <em>character</em> — muted, vivid, playful — without touching its contrast.
/// </remarks>
public enum SchemeVariant
{
    /// <summary>The M3 default: a calm primary (chroma 36), quieter secondary, tertiary 60° round the wheel.</summary>
    TonalSpot,

    /// <summary>Nearly greyscale with a hint of the seed's hue.</summary>
    Neutral,

    /// <summary>Maximum-chroma primary; secondary and tertiary hue-rotated by a table keyed on the seed's hue.</summary>
    Vibrant,

    /// <summary>A playful scheme whose primary is deliberately <em>not</em> the seed's hue (rotated 240°).</summary>
    Expressive,

    /// <summary>The seed's own hue and chroma kept as faithfully as possible, including its container tone.</summary>
    Fidelity,

    /// <summary>Like Fidelity, built for a scheme drawn from content (an image) rather than a brand.</summary>
    Content,

    /// <summary>Pure greyscale.</summary>
    Monochrome,

    /// <summary>A colourful primary on greyscale neutrals.</summary>
    Rainbow,

    /// <summary>Primary and secondary rotated 50° away from the seed; colourful neutrals.</summary>
    FruitSalad,
}


/// <summary>The palette rules of each <see cref="SchemeVariant"/>.</summary>
/// <remarks>
/// The 2021 Material 3 specification, as implemented by material-color-utilities' <c>Scheme*</c>
/// classes. The Vibrant and Expressive hue tables are the reference's own: the rotation applied to
/// secondary and tertiary depends on which band of the wheel the seed falls in, so a vibrant blue and
/// a vibrant yellow both get accents that look intentional rather than one fixed offset.
/// </remarks>
static class SchemeVariants
{
    static readonly double[] VibrantHues = [0, 41, 61, 101, 131, 181, 251, 301, 360];
    static readonly double[] VibrantSecondaryRotations = [18, 15, 10, 12, 15, 18, 15, 12, 12];
    static readonly double[] VibrantTertiaryRotations = [35, 30, 20, 25, 30, 35, 30, 25, 25];

    static readonly double[] ExpressiveHues = [0, 21, 51, 121, 151, 191, 271, 321, 360];
    static readonly double[] ExpressiveSecondaryRotations = [45, 95, 45, 20, 45, 90, 45, 45, 45];
    static readonly double[] ExpressiveTertiaryRotations = [120, 120, 20, 45, 20, 15, 20, 120, 120];

    /// <summary>The seed's hue plus the rotation of whichever band of <paramref name="hues"/> it falls in.</summary>
    public static double RotatedHue(Hct source, double[] hues, double[] rotations)
    {
        var sourceHue = source.Hue;
        if (rotations.Length == 1)
            return ColorMath.SanitizeDegrees(sourceHue + rotations[0]);

        for (var i = 0; i <= hues.Length - 2; i++)
        {
            var thisHue = hues[i];
            var nextHue = hues[i + 1];
            if (thisHue < sourceHue && sourceHue < nextHue)
                return ColorMath.SanitizeDegrees(sourceHue + rotations[i]);
        }

        // Exactly on a band edge: the reference returns the hue unrotated.
        return sourceHue;
    }

    public static (TonalPalette Primary, TonalPalette Secondary, TonalPalette Tertiary, TonalPalette Neutral, TonalPalette NeutralVariant) Palettes(Hct s, SchemeVariant variant)
    {
        var h = s.Hue;
        var c = s.Chroma;
        static TonalPalette P(double hue, double chroma) => TonalPalette.FromHueAndChroma(ColorMath.SanitizeDegrees(hue), chroma);

        return variant switch
        {
            SchemeVariant.Neutral => (P(h, 12), P(h, 8), P(h, 16), P(h, 2), P(h, 2)),
            SchemeVariant.Vibrant => (
                P(h, 200),
                P(RotatedHue(s, VibrantHues, VibrantSecondaryRotations), 24),
                P(RotatedHue(s, VibrantHues, VibrantTertiaryRotations), 32),
                P(h, 10),
                P(h, 12)),
            SchemeVariant.Expressive => (
                P(h + 240, 40),
                P(RotatedHue(s, ExpressiveHues, ExpressiveSecondaryRotations), 24),
                P(RotatedHue(s, ExpressiveHues, ExpressiveTertiaryRotations), 32),
                P(h + 15, 8),
                P(h + 15, 12)),
            SchemeVariant.Fidelity or SchemeVariant.Content => (
                P(h, c),
                P(h, Math.Max(c - 32.0, c * 0.5)),
                TonalPalette.FromHct(DislikeAnalyzer.FixIfDisliked(new TemperatureCache(s).GetAnalogousColors(3, 6)[2])),
                P(h, c / 8.0),
                P(h, (c / 8.0) + 4.0)),
            SchemeVariant.Monochrome => (P(h, 0), P(h, 0), P(h, 0), P(h, 0), P(h, 0)),
            SchemeVariant.Rainbow => (P(h, 48), P(h, 16), P(h + 60, 24), P(h, 0), P(h, 0)),
            SchemeVariant.FruitSalad => (P(h - 50, 48), P(h - 50, 36), P(h, 36), P(h, 10), P(h, 16)),
            _ => (P(h, 36), P(h, 16), P(h + 60, 24), P(h, 6), P(h, 8)),
        };
    }
}
