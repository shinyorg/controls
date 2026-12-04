using System.Globalization;
using Shiny.Controls.Office.Skia;
using Shiny.Controls.Office.Text;
using Shouldly;
using SkiaSharp;
using Xunit;

namespace Shiny.Controls.Office.Tests;

/// <summary>
/// Issue #78: text in scripts the run's font has no glyphs for (Devanagari, CJK, Thai) drew as boxes,
/// and Devanagari drew unshaped even when a font had the glyphs.
/// </summary>
public class ScriptFallbackTests
{
    // कुत्ते - "dogs": क ु त ् त े. The त्त cluster has to join into a conjunct.
    const string Hindi = "कुत्ते";

    static byte[] Font(string name) => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, name));

    /// <summary>
    /// A Devanagari face from the machine, handed over as bytes so the test runs the browser's path:
    /// no platform fonts, only what the app registered. Null on a machine with no Devanagari font.
    /// </summary>
    static byte[]? DevanagariFontBytes()
    {
        using var typeface = SKFontManager.Default.MatchCharacter(0x0915);
        if (typeface is null || !OfficeTextShaper.HasGlyph(typeface, 0x0915))
            return null;

        using var stream = typeface.OpenStream(out _);
        if (stream is null)
            return null;

        using var data = SKData.Create(stream);
        return data?.ToArray();
    }

    static (OfficeFontRegistry Registry, string Carlito, string? Devanagari) Registry()
    {
        var registry = new OfficeFontRegistry();
        var carlito = registry.Register(Font("Carlito-Regular.ttf"))!;
        var bytes = DevanagariFontBytes();
        var devanagari = bytes is null ? null : registry.Register(bytes);
        return (registry, carlito, devanagari);
    }

    [Fact]
    public void LatinText_MeasuresExactlyAsTheFontDoes()
    {
        var (registry, carlito, _) = Registry();
        using var measurer = new SkiaTextMeasurer(registry);
        var font = measurer.GetFont(TextStyle.Default with { FontFamily = carlito, FontSize = 14 });

        measurer.MeasureText("Quarterly results, 2026", font).ShouldBe(font.MeasureText("Quarterly results, 2026"));
    }

    [Fact]
    public void CharactersTheRunFontLacks_GoToARegisteredFaceThatHasThem()
    {
        var (registry, carlito, devanagari) = Registry();
        if (devanagari is null)
            return; // no Devanagari font on this machine to register

        using var measurer = new SkiaTextMeasurer(registry);
        var font = measurer.GetFont(TextStyle.Default with { FontFamily = carlito, FontSize = 14 });
        var text = "Dog " + Hindi;

        var segments = measurer.Shaper.Segment(text, font);

        segments.Count.ShouldBe(2);
        text.Substring(segments[0].Start, segments[0].Length).ShouldBe("Dog ");
        segments[0].Typeface.FamilyName.ShouldBe(carlito);
        text.Substring(segments[1].Start, segments[1].Length).ShouldBe(Hindi);
        segments[1].Typeface.FamilyName.ShouldBe(devanagari);
    }

    [Fact]
    public void ACombiningMark_StaysWithItsBase()
    {
        var (registry, carlito, _) = Registry();
        using var measurer = new SkiaTextMeasurer(registry);
        var font = measurer.GetFont(TextStyle.Default with { FontFamily = carlito, FontSize = 14 });

        // e + combining acute: one cluster, so one piece whatever font has the accent.
        measurer.Shaper.Segment("caf" + "é", font).Count.ShouldBe(1);
    }

    [Fact]
    public void Devanagari_IsShapedIntoAConjunct()
    {
        var (registry, _, devanagari) = Registry();
        if (devanagari is null)
            return;

        using var measurer = new SkiaTextMeasurer(registry);
        var font = measurer.GetFont(TextStyle.Default with { FontFamily = devanagari, FontSize = 20 });

        var shaped = measurer.Shaper.Shape(Hindi, font);

        // Six code points; unshaped that is six glyphs with a visible virama. Shaping joins त्त, so
        // there are fewer glyphs than characters.
        var glyphs = shaped.Runs.Sum(x => x.Glyphs.Length);
        glyphs.ShouldBeLessThan(Hindi.Length);
        shaped.Runs.SelectMany(x => x.Glyphs).ShouldNotContain((ushort)0);
    }

    [Fact]
    public void MeasuringAndDrawing_AgreeOnTheWidth()
    {
        var (registry, carlito, devanagari) = Registry();
        if (devanagari is null)
            return;

        using var measurer = new SkiaTextMeasurer(registry);
        var style = TextStyle.Default with { FontFamily = carlito, FontSize = 20 };
        var text = "Dog " + Hindi;

        var measured = measurer.Measure(text, style).Width;
        measured.ShouldBe(measurer.Shaper.Shape(text, measurer.GetFont(style)).Width, 0.01);
        measured.ShouldBeGreaterThan(measurer.Measure("Dog ", style).Width);

        // The text is drawn: ink lands past the Latin part, where the fallback piece goes.
        using var bitmap = new SKBitmap(400, 60);
        using var canvas = new SKCanvas(bitmap);
        using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = true };
        canvas.Clear(SKColors.White);
        measurer.DrawText(canvas, text, 4, 40, SKTextAlign.Left, style, paint);

        var latinEnd = 4 + (int)Math.Ceiling(measurer.Measure("Dog ", style).Width);
        var inked = Enumerable.Range(latinEnd, Math.Max(0, (int)measured - latinEnd))
            .Any(x => Enumerable.Range(0, 60).Any(y => bitmap.GetPixel(x, y).Red < 128));
        inked.ShouldBeTrue();
    }

    [Fact]
    public void AnAddedSubstitute_ResolvesAFamilyNobodyHas()
    {
        var (registry, carlito, _) = Registry();
        using var measurer = new SkiaTextMeasurer(registry);
        var style = TextStyle.Default with { FontFamily = "Contoso Sans", FontSize = 12 };

        // Measured once before the substitute exists, so the cache has to be invalidated.
        _ = measurer.GetFont(style);
        var generation = measurer.FontGeneration;

        registry.AddSubstitute("Contoso Sans", carlito);

        measurer.FontGeneration.ShouldNotBe(generation);
        measurer.GetFont(style).Typeface.FamilyName.ShouldBe(carlito);
        registry.GetSubstitutes("contoso sans").ShouldBe([carlito]);
    }

    [Fact]
    public void AddingTheSameSubstituteTwice_IsANoOp()
    {
        var registry = new OfficeFontRegistry();
        registry.AddSubstitute("Calibri", "Noto Sans");
        var generation = registry.Generation;

        registry.AddSubstitute("calibri", "noto sans");

        registry.Generation.ShouldBe(generation);
        registry.GetSubstitutes("Calibri").Count.ShouldBe(1);
        registry.RemoveSubstitutes("Calibri").ShouldBeTrue();
        registry.GetSubstitutes("Calibri").ShouldBeEmpty();
    }

    [Theory]
    [InlineData(0x0041, "Latin")]
    [InlineData(0x0020, "Common")]
    [InlineData(0x0031, "Common")]
    [InlineData(0x0915, "Devanagari")]
    [InlineData(0x0E01, "Thai")]
    [InlineData(0x72AC, "Han")]
    [InlineData(0x3042, "Han")]
    [InlineData(0x0627, "Arabic")]
    public void Scripts_AreClassifiedForShaping(int codepoint, string expected)
    {
        var category = CharUnicodeInfo.GetUnicodeCategory(codepoint);
        OfficeTextShaper.ScriptOf(codepoint, category).ToString().ShouldBe(expected);
    }

    [Theory]
    [InlineData("Plain Latin, «quoted» 12%", true)]
    [InlineData("Ünïcödé Łatin", true)]
    [InlineData(Hindi, false)]
    [InlineData("犬", false)]
    [InlineData("สุนัข", false)]
    public void OnlyNonLatinText_TakesTheShapingPath(string text, bool simple)
    {
        // The en dash is U+2013 - punctuation outside Latin-1 still has to take the slow path, since
        // a run's font may lack it.
        var expected = simple && text.All(c => c < 'ɐ');
        OfficeTextShaper.IsSimple(text).ShouldBe(expected);
    }
}
