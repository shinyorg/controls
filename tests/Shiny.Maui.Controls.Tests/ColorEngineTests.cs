using Microsoft.Maui.Graphics;
using Shiny.Maui.Controls.Themes;
using Shouldly;
using Xunit;
using Xunit.Abstractions;

namespace Shiny.Maui.Controls.Tests;

/// <summary>
/// The HCT engine and the dynamic scheme built on it.
/// </summary>
/// <remarks>
/// The anchor values are Google's published Material 3 baseline scheme (seed <c>#6750A4</c>, TonalSpot,
/// standard contrast) — the colours Material Theme Builder and the M3 site state outright. Matching
/// them to the 8-bit grid is the strongest evidence the CAM16 / HCT port is faithful, because every
/// role passes through the viewing conditions, the solver and the role rules to get there.
/// </remarks>
public class ColorEngineTests(ITestOutputHelper output)
{
    static readonly Color Baseline = Color.FromArgb("#6750A4");

    static string Hex(Color c)
    {
        c.ToRgb(out var r, out var g, out var b);
        return $"{r:X2}{g:X2}{b:X2}";
    }

    static double Lstar(Color c)
    {
        static double Lin(float v) => v <= 0.04045f ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        var y = (0.2126 * Lin(c.Red)) + (0.7152 * Lin(c.Green)) + (0.0722 * Lin(c.Blue));
        return y > 216.0 / 24389.0 ? (116 * Math.Cbrt(y)) - 16 : y * 24389.0 / 27.0;
    }

    [Theory]
    [InlineData("#6750A4")]
    [InlineData("#FF0000")]
    [InlineData("#00FF00")]
    [InlineData("#0000FF")]
    [InlineData("#FFFF00")]
    [InlineData("#2563EB")]
    [InlineData("#16A34A")]
    [InlineData("#808080")]
    [InlineData("#000000")]
    [InlineData("#FFFFFF")]
    public void AColourRoundTripsThroughHct(string hex)
    {
        var color = Color.FromArgb(hex);
        var hct = Hct.FromColor(color);
        var back = Hct.From(hct.Hue, hct.Chroma, hct.Tone);

        Hex(back.ToColor()).ShouldBe(hex[1..], $"{hct}");
    }

    /// <summary>The cases material-color-utilities' own <c>hct_test.ts</c> asserts, to the same precision.</summary>
    [Theory]
    [InlineData("#00FF00", 142.139, 108.410, 87.737)]
    [InlineData("#0000FF", 282.788, 87.230, 32.302)]
    public void HctMatchesTheReferenceImplementation(string hex, double hue, double chroma, double tone)
    {
        var hct = Hct.FromColor(Color.FromArgb(hex));
        hct.Hue.ShouldBe(hue, 0.01);
        hct.Chroma.ShouldBe(chroma, 0.01);
        hct.Tone.ShouldBe(tone, 0.01);
    }

    [Fact]
    public void SolvingOutOfGamutMatchesTheReferenceImplementation()
    {
        // hct_test.ts: Hct.from(282.788, 87.230, 90.0) -> (282.239, 19.144, 90.035).
        var hct = Hct.From(282.788, 87.230, 90.0);
        hct.Hue.ShouldBe(282.239, 0.01);
        hct.Chroma.ShouldBe(19.144, 0.01);
        hct.Tone.ShouldBe(90.035, 0.01);
    }

    [Fact]
    public void TheBaselineSeedHasItsPublishedHct()
    {
        var hct = Hct.FromColor(Baseline);
        output.WriteLine(hct.ToString());
        hct.Tone.ShouldBe(40.0, 0.1);
    }

    [Fact]
    public void ToneIsLstar()
    {
        var failures = new List<string>();
        for (var hue = 0; hue < 360; hue += 15)
        {
            foreach (var chroma in new[] { 0.0, 16, 48, 120 })
            {
                foreach (var tone in new[] { 5.0, 10, 25, 40, 50, 60, 75, 90, 95, 99 })
                {
                    var c = Hct.From(hue, chroma, tone).ToColor();
                    var l = Lstar(c);

                    // Half a unit is the 8-bit quantisation step of L* in the mid tones.
                    if (Math.Abs(l - tone) > 0.5)
                        failures.Add($"h{hue} c{chroma} t{tone} came out L*{l:0.00}");
                }
            }
        }

        failures.ShouldBeEmpty(string.Join("\n", failures));
    }

    [Fact]
    public void UnreachableChromaIsReducedNotHueShifted()
    {
        // Blue at tone 90 cannot hold chroma 120 in sRGB; the solver must give the most it can at the
        // same hue and tone, not a different hue that happens to be more chromatic.
        var hct = Hct.From(270, 120, 90);
        hct.Tone.ShouldBe(90, 0.5);
        hct.Chroma.ShouldBeLessThan(120);
        hct.Chroma.ShouldBeGreaterThan(10);
        Math.Abs(hct.Hue - 270).ShouldBeLessThan(2);
    }

    /// <summary>
    /// The baseline seed's tone-90 accents, as material-color-utilities' <c>scheme_test.ts</c> states them
    /// (<c>SchemeAndroid</c> reads them straight off the primary, secondary and tertiary palettes, which
    /// are the TonalSpot palettes).
    /// </summary>
    [Theory]
    [InlineData(false, "PrimaryContainer", "E9DDFF")]
    [InlineData(false, "SecondaryContainer", "E8DEF8")]
    [InlineData(false, "TertiaryContainer", "FFD9E3")]
    [InlineData(false, "PrimaryFixed", "E9DDFF")]
    [InlineData(true, "PrimaryFixed", "E9DDFF")]
    [InlineData(true, "SecondaryFixed", "E8DEF8")]
    [InlineData(true, "TertiaryFixed", "FFD9E3")]
    public void TheBaselineSchemeMatchesTheReference(bool dark, string role, string hex)
    {
        var scheme = new DynamicScheme(Baseline, SchemeVariant.TonalSpot, dark);
        Hex(scheme[role]).ShouldBe(hex, $"{(dark ? "dark" : "light")} {role}");
    }

    [Fact]
    public void TheBaselineSchemeLandsOnTheM3Tones()
    {
        var light = new DynamicScheme(Baseline, SchemeVariant.TonalSpot, false);
        var dark = new DynamicScheme(Baseline, SchemeVariant.TonalSpot, true);

        double T(DynamicScheme s, string role) => Hct.FromColor(s[role]).Tone;

        T(light, "Primary").ShouldBe(40, 0.5);
        T(light, "OnPrimary").ShouldBe(100, 0.5);
        T(light, "OnPrimaryContainer").ShouldBe(30, 0.5);
        T(light, "Surface").ShouldBe(98, 0.5);
        T(light, "SurfaceDim").ShouldBe(87, 0.5);
        T(light, "SurfaceContainerHighest").ShouldBe(90, 0.5);
        T(light, "Outline").ShouldBe(50, 0.5);
        T(light, "OutlineVariant").ShouldBe(80, 0.5);
        T(dark, "Primary").ShouldBe(80, 0.5);
        T(dark, "OnPrimary").ShouldBe(20, 0.5);
        T(dark, "PrimaryContainer").ShouldBe(30, 0.5);
        T(dark, "Surface").ShouldBe(6, 0.5);
        T(dark, "SurfaceBright").ShouldBe(24, 0.5);
        T(dark, "SurfaceContainerLowest").ShouldBe(4, 0.5);
        T(dark, "Outline").ShouldBe(60, 0.5);
    }

    /// <summary>
    /// The ink/ground pairs and the contrast curve each must clear (standard, medium, high) — the
    /// spec's own curves. "Highest" is the highest-contrast surface: surface-dim in light, -bright in dark.
    /// </summary>
    static readonly (string Ink, string Ground, double Normal, double Medium, double High)[] Pairs =
    [
        ("OnPrimary", "Primary", 7, 11, 21),
        ("OnPrimaryContainer", "PrimaryContainer", 4.5, 7, 11),
        ("OnSecondaryContainer", "SecondaryContainer", 4.5, 7, 11),
        ("OnTertiaryContainer", "TertiaryContainer", 4.5, 7, 11),
        ("OnErrorContainer", "ErrorContainer", 4.5, 7, 11),
        ("OnSuccessContainer", "SuccessContainer", 4.5, 7, 11),
        ("OnWarningContainer", "WarningContainer", 4.5, 7, 11),
        ("OnSurface", "Highest", 7, 11, 21),
        ("OnSurfaceVariant", "Highest", 4.5, 7, 11),
        ("InverseOnSurface", "InverseSurface", 7, 11, 21),
        ("Outline", "Highest", 3, 4.5, 7),
    ];

    [Theory]
    [InlineData(SchemeVariant.TonalSpot)]
    [InlineData(SchemeVariant.Vibrant)]
    [InlineData(SchemeVariant.Expressive)]
    [InlineData(SchemeVariant.Fidelity)]
    [InlineData(SchemeVariant.Content)]
    [InlineData(SchemeVariant.Monochrome)]
    [InlineData(SchemeVariant.Rainbow)]
    [InlineData(SchemeVariant.FruitSalad)]
    [InlineData(SchemeVariant.Neutral)]
    public void EveryContrastLevelMeetsItsRatios(SchemeVariant variant)
    {
        var failures = new List<string>();
        var levels = new (double Level, Func<(string, string, double, double, double), double> Pick)[]
        {
            (0, p => p.Item3), (0.5, p => p.Item4), (1, p => p.Item5)
        };

        foreach (var seed in new[] { "#6750A4", "#FFDE3F", "#00A86B", "#E53935" })
        {
            foreach (var dark in new[] { false, true })
            {
                foreach (var (level, pick) in levels)
                {
                    var scheme = new DynamicScheme(Color.FromArgb(seed), variant, dark, level);
                    foreach (var pair in Pairs)
                    {
                        var groundRole = pair.Ground == "Highest" ? (dark ? "SurfaceBright" : "SurfaceDim") : pair.Ground;
                        var ground = scheme[groundRole];
                        var ratio = Contrast.Ratio(scheme[pair.Ink], ground);

                        // A curve can ask for more than any ink can give on that ground (21:1 needs
                        // pure black on pure white); then the most achievable is the bar.
                        var achievable = Math.Max(Contrast.Ratio(Colors.White, ground), Contrast.Ratio(Colors.Black, ground));
                        var needed = Math.Min(pick(pair), achievable);

                        // A twentieth of slack: the solver aims 0.4 L* past the line, and 8-bit
                        // rounding can still land a hair under it.
                        if (ratio < needed - 0.05)
                            failures.Add($"{variant} {seed} {(dark ? "dark" : "light")} @{level}: {pair.Ink} on {groundRole} = {ratio:0.00}, needs {needed:0.00}");
                    }
                }
            }
        }

        failures.ShouldBeEmpty(string.Join("\n", failures));
    }

    [Fact]
    public void RaisingContrastNeverLowersIt()
    {
        var low = new DynamicScheme(Baseline, SchemeVariant.TonalSpot, false, 0);
        var high = new DynamicScheme(Baseline, SchemeVariant.TonalSpot, false, 1);
        Contrast.Ratio(high["OnSurfaceVariant"], high["Surface"])
            .ShouldBeGreaterThan(Contrast.Ratio(low["OnSurfaceVariant"], low["Surface"]));
        Contrast.Ratio(high["Outline"], high["Surface"])
            .ShouldBeGreaterThan(Contrast.Ratio(low["Outline"], low["Surface"]));
    }

    [Fact]
    public void ReducedContrastPinsRolesToTheMinimum()
    {
        var reduced = new DynamicScheme(Baseline, SchemeVariant.TonalSpot, false, -1);
        var normal = new DynamicScheme(Baseline, SchemeVariant.TonalSpot, false, 0);
        Contrast.Ratio(reduced["OnSurface"], reduced["SurfaceDim"])
            .ShouldBeLessThan(Contrast.Ratio(normal["OnSurface"], normal["SurfaceDim"]));
    }

    [Fact]
    public void VariantsAreVisiblyDifferent()
    {
        double Chroma(SchemeVariant v) => Hct.FromColor(new DynamicScheme(Baseline, v, false)["Primary"]).Chroma;

        Chroma(SchemeVariant.Monochrome).ShouldBeLessThan(1);
        Chroma(SchemeVariant.Neutral).ShouldBeLessThan(Chroma(SchemeVariant.TonalSpot));
        Chroma(SchemeVariant.Vibrant).ShouldBeGreaterThan(Chroma(SchemeVariant.TonalSpot));

        // Expressive deliberately moves the primary off the seed's hue.
        var seedHue = Hct.FromColor(Baseline).Hue;
        var expressiveHue = Hct.FromColor(new DynamicScheme(Baseline, SchemeVariant.Expressive, false)["Primary"]).Hue;
        Math.Abs(((expressiveHue - seedHue + 540) % 360) - 180).ShouldBeGreaterThan(60);

        // Fidelity keeps the seed's own tone for the container (outside the 50-59 dead band, which it avoids).
        var fidelity = new DynamicScheme(Color.FromArgb("#B71C1C"), SchemeVariant.Fidelity, false);
        Hct.FromColor(fidelity["PrimaryContainer"]).Tone.ShouldBe(Hct.FromColor(Color.FromArgb("#B71C1C")).Tone, 1.5);
    }

    [Fact]
    public void TheVibrantRotationTableIsApplied()
    {
        // A seed at hue ~ 282 falls in the 251-301 band: secondary +15, tertiary +30.
        var scheme = new DynamicScheme(Baseline, SchemeVariant.Vibrant, false);
        var seedHue = Hct.FromColor(Baseline).Hue;
        scheme.Secondary.Hue.ShouldBe((seedHue + 15) % 360, 0.01);
        scheme.Tertiary.Hue.ShouldBe((seedHue + 30) % 360, 0.01);
    }

    [Fact]
    public void FixedColoursDoNotFlipWithTheScheme()
    {
        var light = new DynamicScheme(Baseline, SchemeVariant.TonalSpot, false);
        var dark = new DynamicScheme(Baseline, SchemeVariant.TonalSpot, true);
        Hex(light["PrimaryFixed"]).ShouldBe(Hex(dark["PrimaryFixed"]));
        Hex(light["OnTertiaryFixedVariant"]).ShouldBe(Hex(dark["OnTertiaryFixedVariant"]));
    }

    [Fact]
    public void ASpringSettlesAndOvershootsOnlyWhenUnderdamped()
    {
        var bouncy = new SpringSpec(800, 0.6);
        var critical = new SpringSpec(3800, 1);

        var easing = bouncy.ToEasing();
        Enumerable.Range(0, 100).Select(i => easing.Ease(i / 100.0)).Max().ShouldBeGreaterThan(1.0);

        var criticalEasing = critical.ToEasing();
        Enumerable.Range(0, 100).Select(i => criticalEasing.Ease(i / 100.0)).Max().ShouldBeLessThanOrEqualTo(1.0001);

        critical.Duration.ShouldBeLessThan(bouncy.Duration);
        easing.Ease(1).ShouldBe(1);
    }

    [Fact]
    public void CubicBezierMatchesItsEndpointsAndShape()
    {
        var standard = ShinyEasing.CubicBezier(0.2, 0, 0, 1);
        standard.Ease(0).ShouldBe(0);
        standard.Ease(1).ShouldBe(1);
        standard.Ease(0.5).ShouldBeGreaterThan(0.75);

        // Linear when the control points sit on the diagonal.
        ShinyEasing.CubicBezier(0.25, 0.25, 0.75, 0.75).Ease(0.3).ShouldBe(0.3, 0.001);
    }
}
