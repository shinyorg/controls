using Shiny.Controls.Office.Text;
using SkiaSharp;

namespace Shiny.Controls.Office.Skia;

/// <summary>
/// Font metrics from SkiaSharp, with substitution for fonts the system does not have.
/// </summary>
/// <remarks>
/// <para>
/// Documents reference fonts nobody outside Office installs — Calibri and Cambria above all. Without a
/// metric-compatible substitute the measured widths differ from the ones the document was written
/// against, and every line breaks in the wrong place. Carlito and Caladea are metric-compatible with
/// Calibri and Cambria respectively.
/// </para>
/// <para>
/// Resolution order is: a face registered in <see cref="OfficeFontRegistry"/> under the requested
/// family, then the same for each substitute, then the platform's own fonts. The registry comes first
/// because on WebAssembly there are no platform fonts at all, and asking for one there returns a
/// wrong-but-non-null fallback rather than failing. Substitutes added with
/// <see cref="OfficeFontRegistry.AddSubstitute"/> are tried before the built-in ones.
/// </para>
/// <para>
/// A run's font often lacks glyphs for some of its characters (Calibri has no Devanagari, CJK or
/// Thai). <see cref="MeasureText"/> and <see cref="DrawText"/> split such text per character onto
/// fonts that have the glyphs and shape it with HarfBuzz, so painters must go through them rather
/// than calling <c>SKFont.MeasureText</c> / <c>SKCanvas.DrawText</c> directly: measuring and
/// drawing then agree, and line wrapping matches what is drawn.
/// </para>
/// </remarks>
public sealed class SkiaTextMeasurer : ITextMeasurer, IDisposable
{
    readonly Dictionary<FontKey, SKFont> fonts = new();
    readonly Dictionary<string, string> resolvedFamilies = new(StringComparer.OrdinalIgnoreCase);
    readonly OfficeTextShaper shaper;
    int registryGeneration = -1;

    public SkiaTextMeasurer(OfficeFontRegistry? registry = null)
    {
        this.Registry = registry ?? OfficeFontRegistry.Default;
        this.shaper = new OfficeTextShaper(this.Registry);
    }

    /// <summary>Application-supplied faces, consulted before the platform's fonts.</summary>
    public OfficeFontRegistry Registry { get; }

    /// <inheritdoc />
    public int FontGeneration => this.Registry.Generation;

    readonly record struct FontKey(string Family, float Size, bool Bold, bool Italic);

    /// <summary>Substitutions tried in order before falling back to the platform default.</summary>
    static readonly Dictionary<string, string[]> Substitutes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Calibri"] = ["Carlito", "Helvetica Neue", "Arial", "Helvetica"],
        ["Aptos"] = ["Carlito", "Helvetica Neue", "Arial", "Helvetica"],
        ["Aptos Display"] = ["Carlito", "Helvetica Neue", "Arial"],
        ["Calibri Light"] = ["Carlito", "Helvetica Neue", "Arial"],
        ["Cambria"] = ["Caladea", "Georgia", "Times New Roman", "Times"],
        ["Cambria Math"] = ["Caladea", "Georgia", "Times New Roman"],
        ["Candara"] = ["Optima", "Gill Sans", "Arial"],
        ["Constantia"] = ["Caladea", "Georgia", "Times New Roman"],
        ["Corbel"] = ["Carlito", "Helvetica Neue", "Arial"],
        ["Segoe UI"] = ["Carlito", "Helvetica Neue", "Arial", "Helvetica"],

        // The slide themes' faces. Each ends on the bundled Carlito or Caladea, so a browser (which
        // has no system fonts) still sets a theme in a proportional face of the right kind rather than
        // the monospace fallback.
        ["Arial"] = ["Helvetica", "Helvetica Neue", "Carlito"],
        ["Helvetica"] = ["Arial", "Helvetica Neue", "Carlito"],
        ["Verdana"] = ["Arial", "Helvetica Neue", "Carlito"],
        ["Tahoma"] = ["Verdana", "Arial", "Carlito"],
        ["Trebuchet MS"] = ["Arial", "Helvetica Neue", "Carlito"],
        ["Century Gothic"] = ["Futura", "Avenir Next", "Arial", "Carlito"],
        ["Gill Sans MT"] = ["Gill Sans", "Arial", "Carlito"],
        ["Georgia"] = ["Times New Roman", "Times", "Caladea"],
        ["Times New Roman"] = ["Times", "Georgia", "Caladea"],
        ["Garamond"] = ["EB Garamond", "Georgia", "Times New Roman", "Caladea"],
        ["Palatino Linotype"] = ["Palatino", "Georgia", "Caladea"],
        ["Book Antiqua"] = ["Palatino", "Georgia", "Caladea"],
        ["Wingdings"] = ["Apple Symbols", "Segoe UI Symbol", "Arial Unicode MS"],
        ["Symbol"] = ["Apple Symbols", "Segoe UI Symbol", "Arial Unicode MS"]
    };

    public TextMetrics Measure(ReadOnlySpan<char> text, TextStyle style)
    {
        var font = this.GetFont(style);
        var metrics = font.Metrics;

        if (text.IsEmpty)
            return new TextMetrics(0, -metrics.Ascent, metrics.Descent);

        return new TextMetrics(this.MeasureText(text, font), -metrics.Ascent, metrics.Descent);
    }

    /// <summary>
    /// The advance width of text in a font, with per-character fallback and shaping - the width
    /// <see cref="DrawText"/> draws it at.
    /// </summary>
    public float MeasureText(ReadOnlySpan<char> text, SKFont font)
    {
        ArgumentNullException.ThrowIfNull(font);

        if (text.IsEmpty)
            return 0;

        this.EnsureCurrent();
        return this.shaper.Measure(text, font);
    }

    /// <summary>
    /// Draws text with per-character font fallback and shaping. Use this in place of
    /// <c>SKCanvas.DrawText</c> so characters the font lacks are drawn from a font that has them.
    /// </summary>
    public void DrawText(SKCanvas canvas, string text, float x, float y, SKTextAlign align, SKFont font, SKPaint paint)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(paint);

        this.EnsureCurrent();
        this.shaper.Draw(canvas, text, x, y, align, font, paint);
    }

    /// <summary>Draws text in a style's font, with fallback and shaping.</summary>
    public void DrawText(SKCanvas canvas, string text, float x, float y, SKTextAlign align, TextStyle style, SKPaint paint)
        => this.DrawText(canvas, text, x, y, align, this.GetFont(style), paint);

    internal OfficeTextShaper Shaper => this.shaper;

    public TextMetrics LineMetrics(TextStyle style)
    {
        var metrics = this.GetFont(style).Metrics;
        return new TextMetrics(0, -metrics.Ascent, metrics.Descent);
    }

    /// <summary>The font for a style, cached — resolving a typeface hits the system font manager.</summary>
    public SKFont GetFont(TextStyle style)
    {
        this.EnsureCurrent();

        var size = (float)Math.Max(1, style.EffectiveFontSize);
        var key = new FontKey(style.FontFamily, size, style.Bold, style.Italic);

        if (this.fonts.TryGetValue(key, out var cached))
            return cached;

        var (typeface, italic, bold) = this.ResolveTypeface(style.FontFamily, style.Bold, style.Italic);
        var font = new SKFont(typeface, size) { Subpixel = true, Edging = SKFontEdging.SubpixelAntialias };

        // A family with no face in the style asked for is slanted or emboldened, as PowerPoint and Word
        // synthesise it, rather than drawn upright or light: italic that comes out upright reads as
        // the text having lost its emphasis.
        if (style.Italic && !italic)
            font.SkewX = SyntheticItalicSkew;

        if (style.Bold && !bold)
            font.Embolden = true;

        this.fonts[key] = font;
        return font;
    }

    void EnsureCurrent()
    {
        // Fonts registered after something was already measured must invalidate the cache, or the
        // first frame's fallback metrics are kept forever and the newly loaded faces never appear.
        if (this.registryGeneration == this.Registry.Generation)
            return;

        this.ClearCache();
        this.registryGeneration = this.Registry.Generation;
    }

    /// <summary>App-added substitutes first, then the built-in table.</summary>
    IEnumerable<string> SubstitutesFor(string requested)
    {
        var builtIn = Substitutes.TryGetValue(requested, out var candidates) ? candidates : [];
        return this.Registry.GetSubstitutes(requested).Concat(builtIn);
    }

    /// <summary>The horizontal skew a synthesised italic is drawn with — Skia's own fake-italic slant.</summary>
    internal const float SyntheticItalicSkew = -0.25f;

    /// <summary>
    /// The face for a family and style, and whether that face really is italic and bold — when it is
    /// not, <see cref="GetFont"/> synthesises the missing style.
    /// </summary>
    (SKTypeface Face, bool Italic, bool Bold) ResolveTypeface(string requested, bool bold, bool italic)
    {
        if (this.Registry.Find(requested, bold, italic) is { } exact)
            return (exact, exact.IsItalic, exact.IsBold);

        // The substitution table is consulted against the registry first: on WebAssembly the platform
        // has nothing, so a bundled Carlito is the only way a Calibri request resolves correctly.
        var substituted = this.SubstitutesFor(requested)
            .Select(candidate => this.Registry.Find(candidate, bold, italic))
            .FirstOrDefault(x => x is not null);

        if (substituted is not null)
            return (substituted, substituted.IsItalic, substituted.IsBold);

        var fontStyle = new SKFontStyle(
            bold ? SKFontStyleWeight.Bold : SKFontStyleWeight.Normal,
            SKFontStyleWidth.Normal,
            italic ? SKFontStyleSlant.Italic : SKFontStyleSlant.Upright);

        var family = this.ResolveFamily(requested);
        var matched = SKTypeface.FromFamilyName(family, fontStyle) ?? SKTypeface.Default;
        if (!italic || matched.IsItalic)
            return (matched, matched.IsItalic, matched.IsBold);

        // The font manager's style match can hand back the upright face of a family that has an
        // italic one — seen with Calibri on macOS, whose regular italic came back upright while its
        // bold italic did not. The family's own face list, read by style and by name, finds it.
        if (FindItalicFace(family, bold) is { } face)
        {
            if (!ReferenceEquals(matched, SKTypeface.Default))
                matched.Dispose();

            return (face, true, face.IsBold || face.FontWeight >= (int)SKFontStyleWeight.SemiBold);
        }

        return (matched, false, matched.IsBold);
    }

    /// <summary>A family's italic (or oblique) face nearest the weight wanted, from its face list.</summary>
    static SKTypeface? FindItalicFace(string family, bool bold)
    {
        try
        {
            using var set = SKFontManager.Default.GetFontStyles(family);
            if (set is null || set.Count == 0)
                return null;

            var faces = Enumerable.Range(0, set.Count).Select(i => (Name: set.GetStyleName(i), Style: set[i])).ToList();
            var index = PickItalicFace(faces, bold);
            return index < 0 ? null : set.CreateTypeface(index);
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// The index of the italic face nearest the wanted weight (normal width preferred), or -1 when the
    /// family has none. A face counts as italic by its slant or by "Italic"/"Oblique" in its style name,
    /// which covers fonts whose slant the platform misreports.
    /// </summary>
    internal static int PickItalicFace(IReadOnlyList<(string? Name, SKFontStyle Style)> faces, bool bold)
    {
        var wanted = bold ? (int)SKFontStyleWeight.Bold : (int)SKFontStyleWeight.Normal;

        return faces
            .Select((face, index) => (face, index))
            .Where(x => IsItalicFace(x.face.Name, x.face.Style))
            .OrderBy(x => Math.Abs(x.face.Style.Weight - wanted))
            .ThenBy(x => Math.Abs(x.face.Style.Width - (int)SKFontStyleWidth.Normal))
            .Select(x => x.index)
            .DefaultIfEmpty(-1)
            .First();

        static bool IsItalicFace(string? name, SKFontStyle style)
            => style.Slant != SKFontStyleSlant.Upright
                || (name?.Contains("Italic", StringComparison.OrdinalIgnoreCase) ?? false)
                || (name?.Contains("Oblique", StringComparison.OrdinalIgnoreCase) ?? false);
    }

    void ClearCache()
    {
        // The shaper's layouts hold these fonts, so it goes first.
        this.shaper.Clear();

        foreach (var font in this.fonts.Values)
            font.Dispose();

        this.fonts.Clear();
        this.resolvedFamilies.Clear();
    }

    string ResolveFamily(string requested)
    {
        if (this.resolvedFamilies.TryGetValue(requested, out var cached))
            return cached;

        var result = requested;

        // SKTypeface.FromFamilyName never returns null for a missing family - it returns the default -
        // so availability has to be checked by asking whether the name came back.
        if (!IsAvailable(requested))
            result = this.SubstitutesFor(requested).FirstOrDefault(IsAvailable) ?? requested;

        this.resolvedFamilies[requested] = result;
        return result;
    }

    static bool IsAvailable(string family)
    {
        using var typeface = SKTypeface.FromFamilyName(family);
        return typeface is not null &&
               string.Equals(typeface.FamilyName, family, StringComparison.OrdinalIgnoreCase);
    }

    public void Dispose()
    {
        this.ClearCache();
        this.shaper.Dispose();
    }
}
