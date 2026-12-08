using System.Text.RegularExpressions;
using Shouldly;
using Xunit;
using Path = System.IO.Path;

namespace Shiny.Blazor.Controls.Tests;

/// <summary>
/// The Blazor themes are hand-maintained CSS now, so nothing generates the v2 token contract
/// (docs/theming/tokens.md) - these scans are what keeps a hand edit from silently dropping a name.
/// </summary>
public class ThemeContractTests
{
    static readonly string[] Roles = ["bar", "sheet", "popover", "card", "control", "scrim"];
    static readonly string[] RecipeFields = ["background", "blur", "saturation", "specular", "rim", "refraction", "shadow", "reduced", "backdrop", "fill"];

    static readonly string[] V2ColourRoles =
    [
        "surface-dim", "surface-bright",
        "primary-fixed", "primary-fixed-dim", "on-primary-fixed", "on-primary-fixed-variant",
        "secondary-fixed", "secondary-fixed-dim", "on-secondary-fixed", "on-secondary-fixed-variant",
        "tertiary-fixed", "tertiary-fixed-dim", "on-tertiary-fixed", "on-tertiary-fixed-variant"
    ];

    static readonly string[] TypeRoles =
    [
        "display-large", "display-medium", "display-small", "headline-large", "headline-medium", "headline-small",
        "title-large", "title-medium", "title-small", "body-large", "body-medium", "body-small",
        "label-large", "label-medium", "label-small"
    ];


    [Fact]
    public void CoreDeclaresEveryV2Token()
    {
        var tokens = Declared(Read("Shiny.Blazor.Controls", "shiny-theme.css"));
        var expected = new List<string>();

        expected.AddRange(V2ColourRoles.Select(r => $"--shiny-color-{r}"));
        expected.AddRange(["--shiny-shape-corner-large-increased", "--shiny-shape-corner-extra-large-increased", "--shiny-shape-corner-extra-extra-large"]);
        expected.AddRange(TypeRoles.Select(r => $"--shiny-type-{r}-emphasized-weight"));

        foreach (var band in new[] { "short", "medium", "long", "extra-long" })
            expected.AddRange(Enumerable.Range(1, 4).Select(i => $"--shiny-motion-duration-{band}{i}"));

        expected.AddRange(new[] { "standard", "standard-accelerate", "standard-decelerate", "emphasized", "emphasized-accelerate", "emphasized-decelerate" }
            .Select(e => $"--shiny-motion-easing-{e}"));

        var springs = new[] { "spatial", "effects" }
            .SelectMany(kind => new[] { "fast", "default", "slow" }.Select(speed => $"{kind}-{speed}"))
            .Concat(["glass-press", "glass-morph"]);

        foreach (var spring in springs)
            expected.AddRange(new[] { "", "-stiffness", "-damping", "-duration" }.Select(suffix => $"--shiny-motion-spring-{spring}{suffix}"));

        expected.AddRange(Roles.SelectMany(role => RecipeFields.Select(f => $"--shiny-material-{role}-{f}")));

        expected.Where(t => !tokens.Contains(t)).ShouldBeEmpty();
    }

    [Fact]
    public void SpringEasingsAreLinearFunctionsEndingAtOne()
    {
        var css = Read("Shiny.Blazor.Controls", "shiny-theme.css");
        var easings = Regex.Matches(css, @"--shiny-motion-spring-[a-z-]+?:\s*(linear\([^)]*\));");
        easings.Count.ShouldBeGreaterThan(10);

        foreach (Match m in easings)
        {
            var points = m.Groups[1].Value["linear(".Length..^1].Split(',').Select(p => Double.Parse(p, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            points[0].ShouldBe(0);
            points[^1].ShouldBe(1);
        }
    }

    [Fact]
    public void AccessibilityBlocksArePresent()
    {
        var css = Read("Shiny.Blazor.Controls", "shiny-theme.css");
        css.ShouldContain("@media (prefers-contrast: more)");
        css.ShouldContain(".shiny-contrast-high");
        css.ShouldContain("@media (prefers-reduced-transparency: reduce)");
        css.ShouldContain("@media (prefers-reduced-motion: reduce)");
        css.ShouldContain("@import url(\"shiny-material.css\")");
    }

    [Fact]
    public void ThemesAreHandMaintained()
    {
        var src = FindSrcRoot();
        var sheets = Directory.EnumerateFiles(src, "shiny-theme*.css", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .Where(f => f.Contains("Shiny.Blazor.Controls", StringComparison.Ordinal))
            .ToList();

        sheets.Count.ShouldBeGreaterThanOrEqualTo(6);
        foreach (var sheet in sheets)
            File.ReadAllText(sheet).ShouldNotContain("auto-generated", customMessage: sheet);
    }

    [Fact]
    public void GlassPutsGlassOnEveryRoleButTheScrim()
    {
        var css = Read("Shiny.Blazor.Controls.Themes.Glass", "shiny-theme-glass.css");

        foreach (var role in Roles.Where(r => r != "scrim"))
        {
            css.ShouldContain($"--shiny-material-{role}-backdrop: blur(var(--shiny-material-{role}-blur)) saturate(var(--shiny-material-{role}-saturation));");
            css.ShouldContain($"--shiny-material-{role}-reduced:");
        }

        css.ShouldNotContain("--shiny-material-scrim-backdrop");
        css.ShouldContain("--shiny-shape-corner-full: 9999px");
        css.ShouldContain("-apple-system, BlinkMacSystemFont, 'SF Pro Text', system-ui");
        css.ShouldNotContain("Liquid Glass");
    }

    [Fact]
    public void MaterialStatesTheBaselineSchemeOutright()
    {
        var css = Read("Shiny.Blazor.Controls.Themes.Material", "shiny-theme-material.css");

        // a few anchors of Google's published baseline (seed #6750A4)
        css.ShouldContain("--shiny-color-primary: #6750A4;");
        css.ShouldContain("--shiny-color-primary: #D0BCFF;");
        css.ShouldContain("--shiny-color-surface-container-highest: #E6E0E9;");
        css.ShouldContain("--shiny-color-surface-container-highest: #36343B;");
        css.ShouldContain("--shiny-color-on-primary-fixed-variant: #4F378B;");
        css.ShouldContain("--shiny-color-surface-bright: #3B383E;");

        foreach (var role in V2ColourRoles)
            Regex.Matches(css, $@"--shiny-color-{role}: #[0-9A-F]{{6}};").Count.ShouldBeGreaterThanOrEqualTo(3, role);
    }


    static HashSet<string> Declared(string css)
        => Regex.Matches(css, @"(--shiny-[a-z0-9-]+)\s*:").Select(m => m.Groups[1].Value).ToHashSet(StringComparer.Ordinal);

    static string Read(string project, string file)
        => File.ReadAllText(Path.Combine(FindSrcRoot(), project, "wwwroot", "css", file));

    static string FindSrcRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "src");
            if (Directory.Exists(Path.Combine(candidate, "Shiny.Blazor.Controls")))
                return candidate;

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate src/ from the test output directory.");
    }
}
