using System.Reflection;
using Microsoft.Maui.Controls.Shapes;
using Shiny.Maui.Controls.Themes;
using Shouldly;
using Xunit;

namespace Shiny.Maui.Controls.Tests;

/// <summary>
/// The runtime theme builder and the material layer: every token present, the environment honoured,
/// and a material that follows a theme swap.
/// </summary>
[Collection(ApplicationResourcesCollection.Name)]
public class ShinyThemeRuntimeTests
{
    static IEnumerable<string> AllKeys() => typeof(ShinyThemeKeys)
        .GetNestedTypes()
        .SelectMany(t => t.GetFields(BindingFlags.Public | BindingFlags.Static))
        .Where(f => f.IsLiteral)
        .Select(f => (string)f.GetRawConstantValue()!);

    public static TheoryData<string> Themes => ["Basic", "Ocean", "Material", "Terminal", "Aurora", "Glass"];

    static ShinyTheme Load(string name)
    {
        var assembly = name == "Basic" ? "Shiny.Maui.Controls" : $"Shiny.Maui.Controls.Themes.{name}";
        return (ShinyTheme)Activator.CreateInstance(Type.GetType($"Shiny.Maui.Controls.Themes.{name}Theme, {assembly}")!)!;
    }

    [Theory]
    [MemberData(nameof(Themes))]
    public void EveryThemeStatesEveryKey(string name)
    {
        var theme = Load(name);
        foreach (var dark in new[] { false, true })
        {
            var d = theme.GetDictionary(dark, default);
            var missing = AllKeys().Where(k => !d.ContainsKey(k)).ToList();
            missing.ShouldBeEmpty($"{name} {(dark ? "dark" : "light")} is missing keys");
        }
    }

    [Fact]
    public void TheSameEnvironmentHandsBackTheSameDictionary()
    {
        var theme = new BasicTheme();
        theme.GetDictionary(false, default).ShouldBeSameAs(theme.GetDictionary(false, default));
        theme.GetDictionary(false, new ShinyThemeEnvironment(ReduceMotion: true)).ShouldNotBeSameAs(theme.GetDictionary(false, default));
    }

    [Fact]
    public void IncreaseContrastRaisesTheLevelUnlessPinned()
    {
        var theme = new BasicTheme();
        theme.EffectiveContrast(default).ShouldBe(0);
        theme.EffectiveContrast(new ShinyThemeEnvironment(IncreaseContrast: true)).ShouldBe(0.5);

        var pinned = ShinyTheme.FromSeed(Colors.Teal, configure: t => t.Scheme.PinContrast = true);
        pinned.EffectiveContrast(new ShinyThemeEnvironment(IncreaseContrast: true)).ShouldBe(0);
    }

    [Fact]
    public void ReduceTransparencyTurnsGlassSolid()
    {
        var theme = Load("Glass");
        var normal = (MaterialRecipe)theme.GetDictionary(false, default)[ShinyThemeKeys.Material.Sheet];
        normal.Kind.ShouldBe(MaterialKind.Glass);

        var reduced = (MaterialRecipe)theme.GetDictionary(false, new ShinyThemeEnvironment(ReduceTransparency: true))[ShinyThemeKeys.Material.Sheet];
        reduced.Kind.ShouldBe(MaterialKind.Solid);
        reduced.Background.Alpha.ShouldBe(1f);
    }

    [Fact]
    public void ReduceMotionCollapsesSpringsAndDurations()
    {
        var d = new BasicTheme().GetDictionary(false, new ShinyThemeEnvironment(ReduceMotion: true));
        d[ShinyThemeKeys.Motion.DurationLong4].ShouldBe(50d);
        d[ShinyThemeKeys.Motion.SpringSpatialSlow].ShouldBeSameAs(d[ShinyThemeKeys.Motion.SpringEffectsFast]);
    }

    [Fact]
    public void ThePersonalityMathsMatchesTheOldPacks()
    {
        // Values the generated v1 dictionaries carried, so a pack keeps its look across the rewrite.
        var ocean = Load("Ocean").GetDictionary(false, default);
        ocean[ShinyThemeKeys.Shape.CornerMedium].ShouldBe(21d);
        ocean[ShinyThemeKeys.Density.ControlHeight].ShouldBe(53d);
        ocean[ShinyThemeKeys.Spacing.Space4].ShouldBe(19d);

        var terminal = Load("Terminal").GetDictionary(false, default);
        terminal[ShinyThemeKeys.Shape.CornerFull].ShouldBe(0d);
        terminal[ShinyThemeKeys.Type.DisplayLargeSize].ShouldBe(54.15);
        ((Shadow)terminal[ShinyThemeKeys.Elevation.Level3]).Opacity.ShouldBe(0f);

        var aurora = Load("Aurora").GetDictionary(false, default);
        aurora[ShinyThemeKeys.Type.BodyMediumAttributes].ShouldBe(FontAttributes.Bold);
        ((Shadow)aurora[ShinyThemeKeys.Elevation.Level1]).Radius.ShouldBe(7.5f);
    }

    [Fact]
    public void AMaterialRoleFollowsATheThemeSwap()
    {
        var app = new Application();
        var basic = new BasicTheme().GetDictionary(false, default);
        app.Resources.MergedDictionaries.Add(basic);

        var border = new Border { StrokeShape = new RoundRectangle() };
        ShinyMaterial.SetRole(border, MaterialRole.Card);
        var page = new ContentPage { Content = border };
        page.Parent = app;

        var card = (MaterialRecipe)basic[ShinyThemeKeys.Material.Card];
        ((SolidColorBrush)border.Background).Color.ShouldBe(card.Background);

        var first = border.Background;
        var dark = new BasicTheme().GetDictionary(true, default);
        app.Resources.MergedDictionaries.Remove(basic);
        app.Resources.MergedDictionaries.Add(dark);

        var darkCard = (MaterialRecipe)dark[ShinyThemeKeys.Material.Card];
        ((SolidColorBrush)border.Background).Color.ShouldBe(darkCard.Background);
        border.Background.ShouldNotBeSameAs(first);

        ShinyMaterial.SetRole(border, null);
    }

    [Fact]
    public void GlassWithNoRendererIsATranslucentFillWithARim()
    {
        var border = new Border { StrokeShape = new RoundRectangle(), StrokeThickness = 0 };
        var recipe = new MaterialRecipe
        {
            Kind = MaterialKind.Glass,
            Background = Colors.White.WithAlpha(0.4f),
            Reduced = Colors.White,
            Rim = 0.4
        };

        ShinyMaterial.SetRecipe(border, recipe);

        var fill = ((SolidColorBrush)border.Background).Color;
        fill.Alpha.ShouldBeGreaterThan(0.8f);
        fill.Alpha.ShouldBeLessThan(1f);
        border.Stroke.ShouldBeOfType<LinearGradientBrush>();
        border.StrokeThickness.ShouldBe(1);

        ShinyMaterial.SetRecipe(border, null);
        border.StrokeThickness.ShouldBe(0);
    }

    [Fact]
    public void ANativeRendererGetsTheGlassAndTheFillGoesTransparent()
    {
        using var _ = FakeGlassRenderer.Install(out var renderer);
        var border = new Border { StrokeShape = new RoundRectangle() };
        ShinyMaterial.SetRecipe(border, new MaterialRecipe { Kind = MaterialKind.Glass, Background = Colors.White.WithAlpha(0.5f), Reduced = Colors.White });

        renderer.Applied.ShouldBe(1);
        ((SolidColorBrush)border.Background).Color.Alpha.ShouldBe(0f);
        ShinyMaterial.GetRendering(border).ShouldBe(MaterialRendering.Backdrop | MaterialRendering.Wash | MaterialRendering.Rim);
    }

    [Fact]
    public void FromSystemAccentFallsBackWhereThereIsNoAccent()
    {
        var theme = ShinyTheme.FromSystemAccent(fallback: Colors.Orange);
        theme.Options.Scheme.Seed.ShouldBe(Colors.Orange);
        theme.Light.ShouldNotBeNull();
    }
}
