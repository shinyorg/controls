using Shiny.Blazor.Controls.Theming;
using Shouldly;
using Xunit;

namespace Shiny.Blazor.Controls.Tests;

/// <summary>
/// The Blazor host's own HCT engine and scheme builder. Reference values are Material Color
/// Utilities' published ones; the solver here is iterative rather than closed-form, so colours are
/// allowed one step of rounding per channel.
/// </summary>
public class ColorSchemeTests
{
    [Theory]
    [InlineData(0xFFFF0000, 27.408, 113.357, 53.237)]
    [InlineData(0xFF00FF00, 142.139, 108.410, 87.737)]
    [InlineData(0xFF0000FF, 282.788, 87.230, 32.302)]
    public void Cam16MatchesReference(uint argb, double hue, double chroma, double tone)
    {
        var hct = Hct.FromArgb(unchecked((int)argb));
        hct.Hue.ShouldBe(hue, 0.01);
        hct.Chroma.ShouldBe(chroma, 0.01);
        hct.Tone.ShouldBe(tone, 0.01);
    }

    [Fact]
    public void BlackAndWhite()
    {
        Hct.FromHex("#000000").Tone.ShouldBe(0, 0.01);
        Hct.FromHex("#FFFFFF").Tone.ShouldBe(100, 0.01);
        Hct.From(120, 40, 0).Hex.ShouldBe("#000000");
        Hct.From(120, 40, 100).Hex.ShouldBe("#FFFFFF");
    }

    [Fact]
    public void ToneIsLstarAndResultIsInGamut()
    {
        var hues = Enumerable.Range(0, 24).Select(i => i * 15.0);
        var chromas = new[] { 4.0, 16.0, 36.0, 48.0, 84.0, 120.0 };
        var tones = new[] { 5.0, 10.0, 25.0, 40.0, 50.0, 60.0, 80.0, 90.0, 95.0, 99.0 };

        var cases = hues.SelectMany(h => chromas.SelectMany(c => tones.Select(t => (h, c, t))));
        foreach (var (h, c, t) in cases)
        {
            var hct = Hct.From(h, c, t);

            // tone is what was asked for, to within one 8-bit rounding step
            hct.Tone.ShouldBe(t, 0.6, $"H{h} C{c} T{t} -> {hct}");

            // never more chroma than asked (a little slack for rounding)
            hct.Chroma.ShouldBeLessThanOrEqualTo(c + 2.5, $"H{h} C{c} T{t} -> {hct}");

            // where there is real chroma, the hue held
            if (hct.Chroma > 10)
                ColorMathDifference(hct.Hue, h).ShouldBeLessThan(4.0, $"H{h} C{c} T{t} -> {hct}");
        }
    }

    [Theory]
    [InlineData("#6750A4")]
    [InlineData("#0055D9")]
    [InlineData("#B3261E")]
    [InlineData("#00711C")]
    [InlineData("#FFC107")]
    public void RoundTripsAnSrgbColour(string hex)
    {
        var source = Hct.FromHex(hex);
        var solved = Hct.From(source.Hue, source.Chroma, source.Tone);
        ChannelDistance(solved.Hex, hex).ShouldBeLessThanOrEqualTo(2, $"{hex} -> {solved}");
    }

    [Fact]
    public void ErrorFamilyMatchesMaterial()
    {
        var light = ShinyColorScheme.Create("#6750A4");
        light["error"].ShouldBe("#BA1A1A");
        light["on-error"].ShouldBe("#FFFFFF");
        ChannelDistance(light["error-container"], "#FFDAD6").ShouldBeLessThanOrEqualTo(1);
        ChannelDistance(light["on-error-container"], "#93000A").ShouldBeLessThanOrEqualTo(1);

        var dark = ShinyColorScheme.Create("#6750A4", isDark: true);
        ChannelDistance(dark["error"], "#FFB4AB").ShouldBeLessThanOrEqualTo(1);
        ChannelDistance(dark["on-error"], "#690005").ShouldBeLessThanOrEqualTo(1);
        ChannelDistance(dark["error-container"], "#93000A").ShouldBeLessThanOrEqualTo(1);
    }

    [Fact]
    public void TonalSpotFromBaselineSeedMatchesMaterial()
    {
        var light = ShinyColorScheme.Create("#6750A4");
        ChannelDistance(light["primary"], "#65558F").ShouldBeLessThanOrEqualTo(2, light["primary"]);
        ChannelDistance(light["secondary"], "#625B71").ShouldBeLessThanOrEqualTo(2, light["secondary"]);
        ChannelDistance(light["tertiary"], "#7E5260").ShouldBeLessThanOrEqualTo(2, light["tertiary"]);
        ChannelDistance(light["surface"], "#FDF7FF").ShouldBeLessThanOrEqualTo(2, light["surface"]);
        ChannelDistance(light["on-surface"], "#1D1B20").ShouldBeLessThanOrEqualTo(2, light["on-surface"]);
    }

    public static IEnumerable<object[]> AllSchemes()
        => Enum.GetValues<SchemeVariant>()
            .SelectMany(v => new[] { false, true }.Select(dark => new object[] { v, dark }));

    [Theory]
    [MemberData(nameof(AllSchemes))]
    public void StandardContrastMeetsWcagAa(SchemeVariant variant, bool dark)
    {
        var scheme = ShinyColorScheme.Create("#2E7D32", variant, 0, dark);

        Ratio(scheme, "on-surface", "surface").ShouldBeGreaterThanOrEqualTo(4.4, Describe(scheme));
        Ratio(scheme, "on-primary", "primary").ShouldBeGreaterThanOrEqualTo(4.4, Describe(scheme));
        Ratio(scheme, "on-secondary", "secondary").ShouldBeGreaterThanOrEqualTo(4.4, Describe(scheme));
        Ratio(scheme, "on-tertiary", "tertiary").ShouldBeGreaterThanOrEqualTo(4.4, Describe(scheme));
        Ratio(scheme, "on-error", "error").ShouldBeGreaterThanOrEqualTo(4.4, Describe(scheme));
        Ratio(scheme, "on-primary-container", "primary-container").ShouldBeGreaterThanOrEqualTo(4.4, Describe(scheme));
        Ratio(scheme, "on-surface-variant", "surface-container-highest").ShouldBeGreaterThanOrEqualTo(4.4, Describe(scheme));
        Ratio(scheme, "on-success-container", "success-container").ShouldBeGreaterThanOrEqualTo(4.4, Describe(scheme));
        Ratio(scheme, "inverse-on-surface", "inverse-surface").ShouldBeGreaterThanOrEqualTo(4.4, Describe(scheme));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void HighContrastReachesSeven(bool dark)
    {
        var scheme = ShinyColorScheme.Create("#6750A4", SchemeVariant.TonalSpot, 1, dark);

        Ratio(scheme, "on-surface", "surface").ShouldBeGreaterThanOrEqualTo(7);
        Ratio(scheme, "on-primary", "primary").ShouldBeGreaterThanOrEqualTo(7);
        Ratio(scheme, "on-primary-container", "primary-container").ShouldBeGreaterThanOrEqualTo(7);
        Ratio(scheme, "primary", "surface").ShouldBeGreaterThanOrEqualTo(6.9);
    }

    [Fact]
    public void ContrastRaisesTheGap()
    {
        var low = ShinyColorScheme.Create("#6750A4", SchemeVariant.TonalSpot, -1);
        var standard = ShinyColorScheme.Create("#6750A4", SchemeVariant.TonalSpot, 0);
        var high = ShinyColorScheme.Create("#6750A4", SchemeVariant.TonalSpot, 1);

        Ratio(low, "outline", "surface").ShouldBeLessThan(Ratio(standard, "outline", "surface"));
        Ratio(standard, "outline", "surface").ShouldBeLessThan(Ratio(high, "outline", "surface"));
    }

    [Fact]
    public void FixedRolesAreTheSameInBothSchemes()
    {
        var light = ShinyColorScheme.Create("#0061A4");
        var dark = ShinyColorScheme.Create("#0061A4", isDark: true);

        light["primary-fixed"].ShouldBe(dark["primary-fixed"]);
        light["on-primary-fixed"].ShouldBe(dark["on-primary-fixed"]);
        Hct.FromHex(light["primary-fixed"]).Tone.ShouldBe(90, 1);
        Hct.FromHex(light["primary-fixed-dim"]).Tone.ShouldBe(80, 1);
    }

    [Fact]
    public void MonochromeIsGrey()
    {
        var scheme = ShinyColorScheme.Create("#E91E63", SchemeVariant.Monochrome);
        foreach (var role in new[] { "primary", "secondary", "surface", "outline" })
        {
            var hex = scheme[role];
            (hex[1..3] == hex[3..5] && hex[3..5] == hex[5..7]).ShouldBeTrue($"{role} {hex}");
        }
    }

    [Fact]
    public void FidelityKeepsTheSeedAsPrimaryContainer()
    {
        // a seed outside tones 50..59, which Material moves out of the awkward middle on purpose
        var scheme = ShinyColorScheme.Create("#FF9800", SchemeVariant.Fidelity);
        ChannelDistance(scheme["primary-container"], "#FF9800").ShouldBeLessThanOrEqualTo(3, scheme["primary-container"]);
    }

    [Fact]
    public void VariantsDiffer()
    {
        var results = Enum.GetValues<SchemeVariant>()
            .Select(v => ShinyColorScheme.Create("#0061A4", v)["tertiary"])
            .ToArray();

        results.Distinct().Count().ShouldBeGreaterThanOrEqualTo(6);
    }

    [Fact]
    public void RotationTablesPickTheHueBand()
    {
        DynamicSchemeRotate(10, [0, 41, 61, 101, 131, 181, 251, 301, 360], [18, 15, 10, 12, 15, 18, 15, 12, 12]).ShouldBe(28);
        DynamicSchemeRotate(200, [0, 41, 61, 101, 131, 181, 251, 301, 360], [18, 15, 10, 12, 15, 18, 15, 12, 12]).ShouldBe(218);
    }

    [Fact]
    public void CssCoversBothSchemesAndEveryRole()
    {
        var light = ShinyColorScheme.Create("#6750A4");
        var dark = ShinyColorScheme.Create("#6750A4", isDark: true);
        var css = ShinyColorScheme.ToCss(light, dark);

        css.ShouldContain(":root:not(#shiny-scheme)");
        css.ShouldContain(".shiny-theme-dark:not(#shiny-scheme)");
        css.ShouldContain("@media (prefers-color-scheme: dark)");
        css.ShouldContain("--shiny-primary: " + light["primary"]);
        css.ShouldContain("--shiny-color-surface-container-highest: " + dark["surface-container-highest"]);

        foreach (var role in light.Roles.Keys)
            css.ShouldContain("--shiny-color-" + role + ":");
    }

    [Fact]
    public void SystemContrastRaisesAnUnpinnedScheme()
    {
        var request = new ShinySchemeRequest("#6750A4", SchemeVariant.TonalSpot, 0, PinContrast: false);
        var standard = ShinyThemeService.BuildSchemeCss(request, systemPrefersMoreContrast: false);
        var raised = ShinyThemeService.BuildSchemeCss(request, systemPrefersMoreContrast: true);
        raised.ShouldNotBe(standard);
        raised.ShouldContain("contrast 0.5");

        var pinned = request with { PinContrast = true };
        ShinyThemeService.BuildSchemeCss(pinned, systemPrefersMoreContrast: true).ShouldBe(standard);

        // already above the floor: left alone
        var high = request with { Contrast = 1 };
        ShinyThemeService.BuildSchemeCss(high, true).ShouldContain("contrast 1");
    }

    [Fact]
    public void BadSeedThrowsFormatException()
        => Should.Throw<FormatException>(() => ShinyColorScheme.Create("not a colour"));


    static double DynamicSchemeRotate(double hue, double[] hues, double[] rotations)
    {
        var method = typeof(Hct).Assembly
            .GetType("Shiny.Blazor.Controls.Theming.DynamicScheme")!
            .GetMethod("Rotate")!;
        return (double)method.Invoke(null, [hue, hues, rotations])!;
    }

    static double Ratio(ShinyColorScheme scheme, string fg, string bg)
    {
        var a = Hct.FromHex(scheme[fg]).Tone;
        var b = Hct.FromHex(scheme[bg]).Tone;
        var ya = 100.0 * Math.Pow((a + 16) / 116.0, 3);
        var yb = 100.0 * Math.Pow((b + 16) / 116.0, 3);
        ya = a > 8 ? ya : a / (24389.0 / 27.0) * 100.0;
        yb = b > 8 ? yb : b / (24389.0 / 27.0) * 100.0;
        return (Math.Max(ya, yb) + 5) / (Math.Min(ya, yb) + 5);
    }

    static string Describe(ShinyColorScheme s) => $"{s.Variant} dark={s.IsDark}";

    static double ColorMathDifference(double a, double b) => 180.0 - Math.Abs(Math.Abs(a - b) - 180.0);

    static int ChannelDistance(string a, string b)
    {
        var x = Convert.ToInt32(a.TrimStart('#'), 16);
        var y = Convert.ToInt32(b.TrimStart('#'), 16);
        return new[] { 16, 8, 0 }.Max(shift => Math.Abs(((x >> shift) & 255) - ((y >> shift) & 255)));
    }
}
