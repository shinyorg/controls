using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using Shiny.Controls.Office.Presentation;
using Shiny.Controls.Office.Shapes;
using Shiny.Controls.Office.Skia;
using Shiny.Controls.Office.Spreadsheet;
using Shiny.Controls.Office.Text;
using Shouldly;
using SkiaSharp;
using Xunit;
using D = DocumentFormat.OpenXml.Drawing;
using P = DocumentFormat.OpenXml.Presentation;
using Package = DocumentFormat.OpenXml.Packaging.PresentationDocument;

namespace Shiny.Controls.Office.Tests;

/// <summary>
/// Decks built the way PowerPoint builds them, drawn the way PowerPoint draws them: placeholders
/// positioned by the master, shapes coloured by their style reference, arrowheads, cropped pictures,
/// text that spills out of its box, and italic in a family whose italic the platform hides.
/// </summary>
public class SlideFidelityTests
{
    const string Ns = "xmlns:a=\"http://schemas.openxmlformats.org/drawingml/2006/main\" " +
                      "xmlns:p=\"http://schemas.openxmlformats.org/presentationml/2006/main\" " +
                      "xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"";

    static Task<SlideDeck> OpenAsync(byte[] bytes)
        => SlideDeck.OpenAsync(new MemoryStream(bytes, writable: false));

    static byte[] Edit(Action<Package> change)
    {
        var buffer = new MemoryStream();
        buffer.Write(SlideFixture.Build());
        using (var document = Package.Open(buffer, true))
        {
            change(document);
            document.Save();
        }

        return buffer.ToArray();
    }

    static SlideMasterPart Master(Package document) => document.PresentationPart!.SlideMasterParts.First();

    static SlideLayoutPart Layout(Package document) => Master(document).SlideLayoutParts.First();

    /// <summary>The fixture's content slide (second in the running order).</summary>
    static SlidePart ContentSlide(Package document)
        => document.PresentationPart!.SlideParts.First(x => x.Slide!.InnerText.Contains("Top level", StringComparison.Ordinal));

    static void AddToSlide(Package document, string xml)
        => ContentSlide(document).Slide!.CommonSlideData!.ShapeTree!.Append(Parse(xml));

    static OpenXmlElement Parse(string xml) => xml.TrimStart().StartsWith("<p:cxnSp", StringComparison.Ordinal)
        ? new P.ConnectionShape(xml)
        : xml.TrimStart().StartsWith("<p:pic", StringComparison.Ordinal) ? new P.Picture(xml) : new P.Shape(xml);

    static SlideShape Named(Slide slide, string name) => slide.Shapes.First(x => x.Name == name);

    static ArgbColor Hex(string value) => DrawingReader.ParseHex(value);

    // ---- 1. placeholders positioned and styled by the master ----

    /// <summary>
    /// PowerPoint's own Office Theme: the layout's title and body placeholders carry no <c>a:xfrm</c>
    /// (and the title no list style), so position, anchoring and size all come from the master.
    /// </summary>
    static byte[] MasterPositionedDeck() => Edit(document =>
    {
        foreach (var shape in Layout(document).SlideLayout!.CommonSlideData!.ShapeTree!.Elements<P.Shape>())
        {
            shape.ShapeProperties!.Transform2D?.Remove();
            shape.ShapeProperties!.GetFirstChild<D.PresetGeometry>()?.Remove();
        }

        var title = Layout(document).SlideLayout!.CommonSlideData!.ShapeTree!.Elements<P.Shape>().First();
        title.TextBody!.BodyProperties!.Anchor = null;
        title.TextBody.ListStyle!.RemoveAllChildren();

        var tree = Master(document).SlideMaster!.CommonSlideData!.ShapeTree!;
        tree.Append(Parse($"""
            <p:sp {Ns}><p:nvSpPr><p:cNvPr id="20" name="Master Title"/><p:cNvSpPr/><p:nvPr><p:ph type="title"/></p:nvPr></p:nvSpPr>
              <p:spPr><a:xfrm><a:off x="838200" y="365125"/><a:ext cx="10515600" cy="1325563"/></a:xfrm><a:prstGeom prst="rect"><a:avLst/></a:prstGeom></p:spPr>
              <p:txBody><a:bodyPr anchor="ctr"><a:normAutofit/></a:bodyPr><a:lstStyle/><a:p><a:r><a:t>Click to edit Master title style</a:t></a:r></a:p></p:txBody></p:sp>
            """));
        tree.Append(Parse($"""
            <p:sp {Ns}><p:nvSpPr><p:cNvPr id="21" name="Master Body"/><p:cNvSpPr/><p:nvPr><p:ph type="body" idx="1"/></p:nvPr></p:nvSpPr>
              <p:spPr><a:xfrm><a:off x="838200" y="1825625"/><a:ext cx="10515600" cy="4351338"/></a:xfrm><a:prstGeom prst="rect"><a:avLst/></a:prstGeom></p:spPr>
              <p:txBody><a:bodyPr lIns="91440" tIns="45720"><a:normAutofit/></a:bodyPr><a:lstStyle/><a:p><a:r><a:t>Click to edit Master text styles</a:t></a:r></a:p></p:txBody></p:sp>
            """));
    });

    [Fact]
    public async Task APlaceholderPositionedOnlyByTheMasterIsDrawnWhereTheMasterPutsIt()
    {
        using var deck = await OpenAsync(MasterPositionedDeck());

        var title = deck.Slides[0].Shapes.Single(x => x.Text?.PlainText == "Deck Title");
        title.X.ShouldBe(OoxmlUnits.EmuToPixels(838200), 0.01);
        title.Y.ShouldBe(OoxmlUnits.EmuToPixels(365125), 0.01);
        title.Width.ShouldBe(OoxmlUnits.EmuToPixels(10515600), 0.01);
        title.Height.ShouldBe(OoxmlUnits.EmuToPixels(1325563), 0.01);

        var body = deck.Slides[1].Shapes.Single(x => x.Text?.PlainText.StartsWith("Top level", StringComparison.Ordinal) == true);
        body.Y.ShouldBe(OoxmlUnits.EmuToPixels(1825625), 0.01);
        body.Height.ShouldBe(OoxmlUnits.EmuToPixels(4351338), 0.01);
    }

    [Fact]
    public async Task AMasterPositionedPlaceholderTakesTheMastersBodyPropertiesAndTextStyles()
    {
        using var deck = await OpenAsync(MasterPositionedDeck());

        // Title: anchored and autofitted by the master's bodyPr, sized by the master's title style.
        var title = deck.Slides[0].Shapes.Single(x => x.Text?.PlainText == "Deck Title");
        title.Text!.Anchor.ShouldBe(TextAnchor.Middle);
        title.Autofit.ShouldBe(TextAutofit.ShrinkOnOverflow);
        title.Text.Paragraphs[0].Runs[0].Style.FontSize.ShouldBe(OoxmlUnits.PointsToPixels(44), 0.01);

        // Body: the layout's list style still applies (28pt, its bullets), the master's insets too.
        var body = deck.Slides[1].Shapes.Single(x => x.Text?.PlainText.StartsWith("Top level", StringComparison.Ordinal) == true);
        body.Text!.Paragraphs[0].Bullet.ShouldBe("•");
        body.Text.Paragraphs[0].Runs[0].Style.FontSize.ShouldBe(OoxmlUnits.PointsToPixels(28), 0.01);
        body.Text.Paragraphs[1].Bullet.ShouldBe("▪");
        body.Text.InsetLeft.ShouldBe(OoxmlUnits.EmuToPixels(91440), 0.01);
    }

    [Fact]
    public async Task ASlideOnALayoutWithNoMatchingPlaceholderStillFindsTheMasters()
    {
        var bytes = Edit(document =>
        {
            // The layout loses its title placeholder altogether; the master has one.
            Layout(document).SlideLayout!.CommonSlideData!.ShapeTree!.Elements<P.Shape>().First().Remove();
            Master(document).SlideMaster!.CommonSlideData!.ShapeTree!.Append(Parse($"""
                <p:sp {Ns}><p:nvSpPr><p:cNvPr id="20" name="Master Title"/><p:cNvSpPr/><p:nvPr><p:ph type="title"/></p:nvPr></p:nvSpPr>
                  <p:spPr><a:xfrm><a:off x="457200" y="274638"/><a:ext cx="8229600" cy="1143000"/></a:xfrm></p:spPr>
                  <p:txBody><a:bodyPr/><a:lstStyle/><a:p><a:r><a:t>Title</a:t></a:r></a:p></p:txBody></p:sp>
                """));
        });

        using var deck = await OpenAsync(bytes);

        var title = deck.Slides[0].Shapes.Single(x => x.Text?.PlainText == "Deck Title");
        title.X.ShouldBe(OoxmlUnits.EmuToPixels(457200), 0.01);
        title.Width.ShouldBe(OoxmlUnits.EmuToPixels(8229600), 0.01);
    }

    // ---- 2. shapes coloured by their style reference ----

    /// <summary>The XML PowerPoint writes for Insert ▸ Shape: geometry only, colour from <c>p:style</c>.</summary>
    static string StyledShape(string name, string spPrExtra = "", string fillIdx = "1") => $"""
        <p:sp {Ns}><p:nvSpPr><p:cNvPr id="40" name="{name}"/><p:cNvSpPr/><p:nvPr/></p:nvSpPr>
          <p:spPr><a:xfrm><a:off x="914400" y="914400"/><a:ext cx="1828800" cy="914400"/></a:xfrm><a:prstGeom prst="ellipse"><a:avLst/></a:prstGeom>{spPrExtra}</p:spPr>
          <p:style>
            <a:lnRef idx="1"><a:schemeClr val="accent1"><a:shade val="50000"/></a:schemeClr></a:lnRef>
            <a:fillRef idx="{fillIdx}"><a:schemeClr val="accent1"/></a:fillRef>
            <a:effectRef idx="0"><a:schemeClr val="accent1"/></a:effectRef>
            <a:fontRef idx="minor"><a:schemeClr val="lt1"/></a:fontRef>
          </p:style>
          <p:txBody><a:bodyPr rtlCol="0" anchor="ctr"/><a:lstStyle/><a:p><a:pPr algn="ctr"/><a:r><a:rPr lang="en-US"/><a:t>Styled</a:t></a:r></a:p></p:txBody></p:sp>
        """;

    [Fact]
    public async Task AShapeStyledOnlyByItsStyleReferenceTakesTheThemesFillAndLine()
    {
        using var deck = await OpenAsync(Edit(document => AddToSlide(document, StyledShape("Styled"))));

        var shape = Named(deck.Slides[1], "Styled");

        // fillRef idx 1 is the theme's first fill style, solid phClr, so: Accent 1.
        shape.Fill.Solid.ShouldBe(Hex(SlideFixture.ThemeAccent1));

        // lnRef idx 1 is the first line style, in Accent 1 shaded to half.
        shape.Outline.ShouldNotBeNull();
        shape.Outline.Color.ShouldBe(new ArgbColor(255, 0x22, 0x39, 0x62));

        // fontRef: white text.
        shape.Text!.Paragraphs[0].Runs[0].Style.Color.ShouldBe(Hex("FFFFFF"));
    }

    [Fact]
    public async Task AStyleReferencePhClrInAThemeGradientTakesTheReferencesColour()
    {
        var bytes = Edit(document =>
        {
            var formats = Master(document).ThemePart!.Theme!.ThemeElements!.FormatScheme!;
            formats.FillStyleList!.Append(new D.GradientFill(new D.GradientStopList(
                new D.GradientStop(new D.SchemeColor(new D.Tint { Val = 50000 }) { Val = D.SchemeColorValues.PhColor }) { Position = 0 },
                new D.GradientStop(new D.SchemeColor { Val = D.SchemeColorValues.PhColor }) { Position = 100000 })));

            AddToSlide(document, StyledShape("Gradient", fillIdx: "2"));
        });

        using var deck = await OpenAsync(bytes);

        var fill = Named(deck.Slides[1], "Gradient").Fill;
        fill.GradientStops.Count.ShouldBe(2);
        fill.GradientStops[1].Color.ShouldBe(Hex(SlideFixture.ThemeAccent1));
    }

    [Fact]
    public async Task AShapesOwnFillAndLineWinOverItsStyleReference()
    {
        var bytes = Edit(document =>
        {
            AddToSlide(document, StyledShape("NoFill", "<a:noFill/><a:ln><a:noFill/></a:ln>"));
            AddToSlide(document, StyledShape("Wide", "<a:ln w=\"38100\"/>").Replace("id=\"40\"", "id=\"41\""));
        });

        using var deck = await OpenAsync(bytes);

        var none = Named(deck.Slides[1], "NoFill");
        none.Fill.IsEmpty.ShouldBeTrue();
        none.Outline.ShouldBeNull();

        // A width of its own, the style's colour.
        var wide = Named(deck.Slides[1], "Wide");
        wide.Outline!.Width.ShouldBe(OoxmlUnits.EmuToPixels(38100), 0.01);
        wide.Outline.Color.ShouldBe(new ArgbColor(255, 0x22, 0x39, 0x62));
    }

    [Fact]
    public async Task AConnectorTakesItsLineFromItsStyleReference()
    {
        var bytes = Edit(document => AddToSlide(document, $"""
            <p:cxnSp {Ns}><p:nvCxnSpPr><p:cNvPr id="50" name="Connector"/><p:cNvCxnSpPr/><p:nvPr/></p:nvCxnSpPr>
              <p:spPr><a:xfrm><a:off x="914400" y="914400"/><a:ext cx="1828800" cy="0"/></a:xfrm><a:prstGeom prst="straightConnector1"><a:avLst/></a:prstGeom></p:spPr>
              <p:style><a:lnRef idx="1"><a:schemeClr val="accent2"/></a:lnRef><a:fillRef idx="0"><a:schemeClr val="accent2"/></a:fillRef><a:effectRef idx="0"><a:schemeClr val="accent2"/></a:effectRef><a:fontRef idx="minor"><a:schemeClr val="tx1"/></a:fontRef></p:style>
            </p:cxnSp>
            """));

        using var deck = await OpenAsync(bytes);

        var connector = deck.Slides[1].Shapes.Single(x => x.Id == 50);
        connector.Outline!.Color.ShouldBe(Hex("ED7D31"));
    }

    // ---- 3. arrowheads ----

    [Fact]
    public async Task LineEndsAreReadOffTheLine()
    {
        var bytes = Edit(document => AddToSlide(document, $"""
            <p:cxnSp {Ns}><p:nvCxnSpPr><p:cNvPr id="51" name="Arrow"/><p:cNvCxnSpPr/><p:nvPr/></p:nvCxnSpPr>
              <p:spPr><a:xfrm><a:off x="914400" y="914400"/><a:ext cx="1828800" cy="914400"/></a:xfrm><a:prstGeom prst="straightConnector1"><a:avLst/></a:prstGeom>
                <a:ln w="19050"><a:solidFill><a:srgbClr val="000000"/></a:solidFill><a:headEnd type="oval" w="sm" len="sm"/><a:tailEnd type="triangle" w="lg" len="med"/></a:ln></p:spPr>
            </p:cxnSp>
            """));

        using var deck = await OpenAsync(bytes);

        var outline = deck.Slides[1].Shapes.Single(x => x.Id == 51).Outline!;
        outline.TailEnd.ShouldBe(new LineEndStyle(LineEndKind.Triangle, LineEndSize.Large, LineEndSize.Medium));
        outline.HeadEnd.ShouldBe(new LineEndStyle(LineEndKind.Oval, LineEndSize.Small, LineEndSize.Small));
    }

    [Fact]
    public void ATailEndIsDrawnAsAnArrowheadAtTheLinesEnd()
    {
        static int InkAround(ShapeOutline outline)
        {
            using var bitmap = new SKBitmap(200, 100);
            using var canvas = new SKCanvas(bitmap);
            using var fill = new SKPaint { IsAntialias = false, Style = SKPaintStyle.Fill };
            using var stroke = new SKPaint { IsAntialias = false, Style = SKPaintStyle.Stroke };
            canvas.Clear(SKColors.White);

            ShapePainting.DrawShape(canvas, fill, stroke, ShapeGeometry.Line, new SKRect(10, 50, 190, 50), null, outline);

            // Ink off the line's axis near its end: only an arrowhead puts any there.
            var ink = 0;
            for (var x = 175; x < 190; x++)
            {
                for (var y = 52; y < 58; y++)
                    ink += bitmap.GetPixel(x, y).Red < 128 ? 1 : 0;
            }

            return ink;
        }

        var plain = new ShapeOutline(new ArgbColor(255, 0, 0, 0), 2);
        InkAround(plain).ShouldBe(0);
        InkAround(plain with { TailEnd = new LineEndStyle(LineEndKind.Triangle) }).ShouldBeGreaterThan(0);
    }

    // ---- 4. picture cropping ----

    static byte[] Png()
    {
        using var bitmap = new SKBitmap(8, 8);
        bitmap.Erase(SKColors.Red);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    [Fact]
    public async Task APicturesSourceRectangleAndFrameShapeAreRead()
    {
        var bytes = Edit(document =>
        {
            var slide = ContentSlide(document);
            var image = slide.AddImagePart(ImagePartType.Png);
            using (var stream = new MemoryStream(Png()))
                image.FeedData(stream);

            AddToSlide(document, $"""
                <p:pic {Ns}><p:nvPicPr><p:cNvPr id="60" name="Cropped"/><p:cNvPicPr/><p:nvPr/></p:nvPicPr>
                  <p:blipFill><a:blip r:embed="{slide.GetIdOfPart(image)}"/><a:srcRect l="25000" t="10000" r="25000" b="-10000"/><a:stretch><a:fillRect/></a:stretch></p:blipFill>
                  <p:spPr><a:xfrm><a:off x="914400" y="914400"/><a:ext cx="914400" cy="914400"/></a:xfrm><a:prstGeom prst="ellipse"><a:avLst/></a:prstGeom></p:spPr></p:pic>
                """);
        });

        using var deck = await OpenAsync(bytes);

        var picture = deck.Slides[1].Shapes.Single(x => x.Id == 60);
        picture.ImageCrop.ShouldBe(new ImageCrop(0.25, 0.10, 0.25, -0.10));
        picture.ImageGeometry.ShouldBe(ShapeGeometry.Ellipse);
    }

    [Fact]
    public void ACroppedPictureIsStretchedSoOnlyItsSourceRectangleFillsTheFrame()
    {
        var frame = new SKRect(100, 100, 200, 200);

        // A quarter off each side: the whole picture is twice the frame, centred on it.
        SlidePainter.CroppedDestination(frame, new ImageCrop(0.25, 0.25, 0.25, 0.25))
            .ShouldBe(new SKRect(50, 50, 250, 250));

        // Only the left half shown: the picture runs off the right.
        SlidePainter.CroppedDestination(frame, new ImageCrop(0, 0, 0.5, 0))
            .ShouldBe(new SKRect(100, 100, 300, 200));

        SlidePainter.CroppedDestination(frame, null).ShouldBe(frame);
    }

    // ---- 5. overflow and autofit ----

    [Fact]
    public async Task SlideTextSpillsOutOfItsBoxUnlessTheBoxClipsIt()
    {
        var bytes = Edit(document =>
        {
            AddToSlide(document, $"""
                <p:sp {Ns}><p:nvSpPr><p:cNvPr id="70" name="Spills"/><p:cNvSpPr txBox="1"/><p:nvPr/></p:nvSpPr>
                  <p:spPr><a:xfrm><a:off x="914400" y="914400"/><a:ext cx="914400" cy="91440"/></a:xfrm></p:spPr>
                  <p:txBody><a:bodyPr/><a:lstStyle/><a:p><a:r><a:t>Text</a:t></a:r></a:p></p:txBody></p:sp>
                """);
            AddToSlide(document, $"""
                <p:sp {Ns}><p:nvSpPr><p:cNvPr id="71" name="Clips"/><p:cNvSpPr txBox="1"/><p:nvPr/></p:nvSpPr>
                  <p:spPr><a:xfrm><a:off x="914400" y="914400"/><a:ext cx="914400" cy="91440"/></a:xfrm></p:spPr>
                  <p:txBody><a:bodyPr vertOverflow="clip"/><a:lstStyle/><a:p><a:r><a:t>Text</a:t></a:r></a:p></p:txBody></p:sp>
                """);
        });

        using var deck = await OpenAsync(bytes);

        Named(deck.Slides[1], "Spills").Text!.ClipsOverflow.ShouldBeFalse();
        Named(deck.Slides[1], "Clips").Text!.ClipsOverflow.ShouldBeTrue();
    }

    [Fact]
    public void TextThatSpillsIsPaintedPastTheBoxAndClippedTextIsNot()
    {
        static int InkBelow(bool clips)
        {
            var body = new ShapeTextBody([
                new ShapeParagraph([new StyledRun("Overflowing", TextStyle.Default with { FontSize = 24 })]),
                new ShapeParagraph([new StyledRun("Second line", TextStyle.Default with { FontSize = 24 })])
            ]) { ClipsOverflow = clips };

            using var measurer = new SkiaTextMeasurer();
            using var bitmap = new SKBitmap(300, 200);
            using var canvas = new SKCanvas(bitmap);
            using var fill = new SKPaint { IsAntialias = true };
            using var stroke = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke };
            canvas.Clear(SKColors.White);

            // A box one line tall: the second line lies wholly below it.
            ShapeTextPainter.Draw(canvas, fill, stroke, measurer, body, new SKRect(10, 10, 290, 50));

            var ink = 0;
            for (var y = 51; y < 200; y++)
            {
                for (var x = 0; x < 300; x++)
                    ink += bitmap.GetPixel(x, y).Red < 128 ? 1 : 0;
            }

            return ink;
        }

        InkBelow(clips: false).ShouldBeGreaterThan(0);
        InkBelow(clips: true).ShouldBe(0);
    }

    [Fact]
    public void MiddleAnchoredTextThatSpillsSpillsBothWays()
    {
        var body = new ShapeTextBody([
            new ShapeParagraph([new StyledRun("One", TextStyle.Default with { FontSize = 20 })]),
            new ShapeParagraph([new StyledRun("Two", TextStyle.Default with { FontSize = 20 })]),
            new ShapeParagraph([new StyledRun("Three", TextStyle.Default with { FontSize = 20 })])
        ]) { Anchor = TextAnchor.Middle, InsetTop = 0, InsetBottom = 0, ClipsOverflow = false };

        var measurer = new FixedMeasurer();
        ShapeTextLayout.Layout(body, 200, 20, measurer).Top.ShouldBeLessThan(0);
        ShapeTextLayout.Layout(body with { ClipsOverflow = true }, 200, 20, measurer).Top.ShouldBe(0);
    }

    [Fact]
    public async Task NormalAutofitShrinksByTheRecordedScaleAndSpacingReduction()
    {
        var bytes = Edit(document => AddToSlide(document, $"""
            <p:sp {Ns}><p:nvSpPr><p:cNvPr id="72" name="Shrunk"/><p:cNvSpPr txBox="1"/><p:nvPr/></p:nvSpPr>
              <p:spPr><a:xfrm><a:off x="914400" y="914400"/><a:ext cx="2743200" cy="914400"/></a:xfrm></p:spPr>
              <p:txBody><a:bodyPr><a:normAutofit fontScale="62500" lnSpcReduction="20000"/></a:bodyPr><a:lstStyle/>
                <a:p><a:r><a:rPr sz="4000"/><a:t>Shrunk text</a:t></a:r></a:p></p:txBody></p:sp>
            """));

        using var deck = await OpenAsync(bytes);

        var shape = Named(deck.Slides[1], "Shrunk");
        shape.Autofit.ShouldBe(TextAutofit.ShrinkOnOverflow);
        shape.Text!.FontScale.ShouldBe(0.625, 0.0001);
        shape.Text.LineSpaceReduction.ShouldBe(0.2, 0.0001);

        var laid = ShapeTextLayout.Layout(shape.Text, shape.Width, shape.Height, new FixedMeasurer());
        laid.Paragraphs[0].Lines[0].Runs[0].Style.FontSize.ShouldBe(OoxmlUnits.PointsToPixels(40) * 0.625, 0.01);
        laid.Paragraphs[0].LineSpacing.ShouldBe(0.8, 0.0001);
    }

    sealed class FixedMeasurer : ITextMeasurer
    {
        public TextMetrics Measure(ReadOnlySpan<char> text, TextStyle style)
            => new(text.Length * 8, style.FontSize * 0.8, style.FontSize * 0.2);

        public TextMetrics LineMetrics(TextStyle style)
            => new(0, style.FontSize * 0.8, style.FontSize * 0.2);
    }

    // ---- 6. italic faces ----

    static byte[] Font(string name) => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, name));

    [Fact]
    public void AFamilysItalicFaceIsFoundByNameWhenItsSlantIsMisreported()
    {
        // Calibri on macOS: regular, an italic whose slant comes back upright, bold, bold italic.
        var faces = new List<(string? Name, SKFontStyle Style)>
        {
            ("Regular", new SKFontStyle(SKFontStyleWeight.Normal, SKFontStyleWidth.Normal, SKFontStyleSlant.Upright)),
            ("Italic", new SKFontStyle(SKFontStyleWeight.Normal, SKFontStyleWidth.Normal, SKFontStyleSlant.Upright)),
            ("Bold", new SKFontStyle(SKFontStyleWeight.Bold, SKFontStyleWidth.Normal, SKFontStyleSlant.Upright)),
            ("Bold Italic", new SKFontStyle(SKFontStyleWeight.Bold, SKFontStyleWidth.Normal, SKFontStyleSlant.Italic))
        };

        SkiaTextMeasurer.PickItalicFace(faces, bold: false).ShouldBe(1);
        SkiaTextMeasurer.PickItalicFace(faces, bold: true).ShouldBe(3);
        SkiaTextMeasurer.PickItalicFace(faces.Take(1).ToList(), bold: false).ShouldBe(-1);
    }

    [Fact]
    public void ARegisteredItalicFaceIsUsedForItalicText()
    {
        var registry = new OfficeFontRegistry();
        var family = registry.Register(Font("Carlito-Regular.ttf"))!;
        registry.Register(Font("Carlito-Italic.ttf"));

        using var measurer = new SkiaTextMeasurer(registry);
        var font = measurer.GetFont(TextStyle.Default with { FontFamily = family, Italic = true });

        font.Typeface.IsItalic.ShouldBeTrue();
        font.SkewX.ShouldBe(0);
    }

    [Fact]
    public void ItalicInAFamilyWithNoItalicFaceIsSlantedRatherThanDrawnUpright()
    {
        var registry = new OfficeFontRegistry();
        var family = registry.Register(Font("Carlito-Regular.ttf"))!;

        using var measurer = new SkiaTextMeasurer(registry);

        measurer.GetFont(TextStyle.Default with { FontFamily = family, Italic = true }).SkewX
            .ShouldBe(SkiaTextMeasurer.SyntheticItalicSkew);

        measurer.GetFont(TextStyle.Default with { FontFamily = family }).SkewX.ShouldBe(0);
        measurer.GetFont(TextStyle.Default with { FontFamily = family, Bold = true }).Embolden.ShouldBeTrue();
    }
}
