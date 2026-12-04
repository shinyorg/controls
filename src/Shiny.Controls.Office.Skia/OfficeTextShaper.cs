using System.Globalization;
using System.Text;
using HarfBuzzSharp;
using SkiaSharp;
using SkiaSharp.HarfBuzz;

namespace Shiny.Controls.Office.Skia;

/// <summary>
/// Turns a string and a font into positioned glyphs, with per-character font fallback and shaping.
/// </summary>
/// <remarks>
/// <para>
/// A run in a document names one font, and that font often has no glyph for some of its characters:
/// Calibri (or Carlito) has no Devanagari, no CJK and no Thai. Drawing the run with that font alone
/// draws boxes. Here the run is split wherever its font is missing a glyph, and the missing
/// characters go to a font that has them: a face registered in <see cref="OfficeFontRegistry"/>
/// first (the only source in a browser, which has no system fonts), then the platform's font manager.
/// </para>
/// <para>
/// Each piece is then shaped with HarfBuzz, which is what makes Devanagari readable: vowel signs move
/// around their consonant and consonant clusters join into conjuncts. Plain <c>DrawText</c> only maps
/// characters to glyphs one by one. When the native HarfBuzz library is missing from a head the
/// pieces are still drawn with the right fonts, just unshaped.
/// </para>
/// <para>
/// Text made only of Latin characters (up to U+024F) skips all of this and goes straight to the font, so a
/// spreadsheet of Latin text measures and draws exactly as it did before.
/// </para>
/// </remarks>
sealed class OfficeTextShaper(OfficeFontRegistry registry) : IDisposable
{
    const int MaxCachedLayouts = 4096;

    readonly Dictionary<LayoutKey, ShapedText> layouts = new();
    readonly Dictionary<SKTypeface, List<SKTypeface>> fallbacksByPrimary = new();
    readonly HashSet<(SKTypeface Primary, int Codepoint)> uncovered = new();
    readonly List<SKTypeface> ownedTypefaces = new();
    readonly Dictionary<(SKTypeface Typeface, float Size, bool Embolden), SKFont> fallbackFonts = new();
    readonly Dictionary<SKTypeface, SKShaper?> shapers = new();

    static bool? harfBuzzAvailable;

    readonly record struct LayoutKey(string Text, SKFont Font);

    /// <summary>One font's worth of positioned glyphs, relative to the text's origin.</summary>
    internal sealed record GlyphRun(SKFont Font, ushort[] Glyphs, SKPoint[] Positions);

    internal sealed class ShapedText(IReadOnlyList<GlyphRun> runs, float width) : IDisposable
    {
        SKTextBlob? blob;
        bool built;

        public IReadOnlyList<GlyphRun> Runs { get; } = runs;
        public float Width { get; } = width;

        public SKTextBlob? Blob
        {
            get
            {
                if (this.built)
                    return this.blob;

                this.built = true;
                using var builder = new SKTextBlobBuilder();
                foreach (var run in this.Runs.Where(x => x.Glyphs.Length > 0))
                {
                    var buffer = builder.AllocatePositionedRun(run.Font, run.Glyphs.Length);
                    buffer.SetGlyphs(run.Glyphs);
                    buffer.SetPositions(run.Positions);
                }

                this.blob = builder.Build();
                return this.blob;
            }
        }

        public void Dispose() => this.blob?.Dispose();
    }

    /// <summary>
    /// True when the text needs nothing beyond the font it names: every character is Latin (up to
    /// U+024F), which every face this code resolves to covers and none of which needs shaping.
    /// </summary>
    public static bool IsSimple(ReadOnlySpan<char> text)
    {
        foreach (var c in text)
        {
            if (c >= 'ɐ')
                return false;
        }

        return true;
    }

    public float Measure(ReadOnlySpan<char> text, SKFont font)
    {
        if (IsSimple(text))
            return font.MeasureText(text);

        return this.Shape(text.ToString(), font).Width;
    }

    public void Draw(SKCanvas canvas, string text, float x, float y, SKTextAlign align, SKFont font, SKPaint paint)
    {
        if (string.IsNullOrEmpty(text))
            return;

        if (IsSimple(text))
        {
            canvas.DrawText(text, x, y, align, font, paint);
            return;
        }

        var shaped = this.Shape(text, font);
        var left = align switch
        {
            SKTextAlign.Center => x - (shaped.Width / 2),
            SKTextAlign.Right => x - shaped.Width,
            _ => x
        };

        if (shaped.Blob is { } blob)
            canvas.DrawText(blob, left, y, paint);
    }

    /// <summary>The shaped form of a string, cached: the views redraw the same text every frame.</summary>
    internal ShapedText Shape(string text, SKFont font)
    {
        var key = new LayoutKey(text, font);
        if (this.layouts.TryGetValue(key, out var cached))
            return cached;

        if (this.layouts.Count >= MaxCachedLayouts)
            this.ClearLayouts();

        var runs = new List<GlyphRun>();
        var x = 0f;

        foreach (var segment in this.Segment(text, font))
        {
            var segmentFont = this.FontFor(segment.Typeface, font);
            var piece = text.Substring(segment.Start, segment.Length);
            var run = this.ShapeSegment(piece, segmentFont, x, out var advance);
            runs.Add(run);
            x += advance;
        }

        var shaped = new ShapedText(runs, x);
        this.layouts[key] = shaped;
        return shaped;
    }

    GlyphRun ShapeSegment(string text, SKFont font, float x, out float advance)
    {
        if (this.ShaperFor(font.Typeface) is { } shaper)
        {
            var result = shaper.Shape(text, x, 0, font);
            var glyphs = new ushort[result.Codepoints.Length];
            for (var i = 0; i < glyphs.Length; i++)
                glyphs[i] = (ushort)result.Codepoints[i];

            advance = result.Width;
            return new GlyphRun(font, glyphs, result.Points);
        }

        // No HarfBuzz on this head: the right glyphs from the right font, laid side by side.
        var unshaped = font.GetGlyphs(text);
        var widths = font.GetGlyphWidths(unshaped);
        var positions = new SKPoint[unshaped.Length];
        var pen = x;
        for (var i = 0; i < unshaped.Length; i++)
        {
            positions[i] = new SKPoint(pen, 0);
            pen += widths[i];
        }

        advance = pen - x;
        return new GlyphRun(font, unshaped, positions);
    }

    internal readonly record struct TextSegment(int Start, int Length, SKTypeface Typeface);

    /// <summary>
    /// Splits text into pieces that share a typeface and a script, so each can be shaped on its own.
    /// </summary>
    /// <remarks>
    /// Combining marks and joiners stay with the character before them whatever font covers them —
    /// HarfBuzz has to see a consonant and its vowel sign together to place the sign. Spaces and
    /// punctuation stay in the current piece when its font has them, so a line of Hindi words is one
    /// piece rather than one per word.
    /// </remarks>
    internal List<TextSegment> Segment(string text, SKFont font)
    {
        var primary = font.Typeface ?? SKTypeface.Default;
        var segments = new List<TextSegment>();

        var start = 0;
        SKTypeface? current = null;
        var currentScript = TextScript.Common;
        var index = 0;

        foreach (var rune in text.EnumerateRunes())
        {
            var category = Rune.GetUnicodeCategory(rune);
            var attached = IsAttached(rune.Value, category);

            // A mark takes the script of its base, so it never splits a cluster in two.
            var script = attached ? TextScript.Common : ScriptOf(rune.Value, category);
            SKTypeface typeface;

            if (current is not null && attached)
            {
                typeface = current;
            }
            else if (current is not null && script == TextScript.Common && IsNeutral(category) && HasGlyph(current, rune.Value))
            {
                typeface = current;
            }
            else
            {
                typeface = this.TypefaceFor(rune.Value, primary);
            }

            var scriptChanged = script != TextScript.Common &&
                                currentScript != TextScript.Common &&
                                script != currentScript;

            if (current is null)
            {
                current = typeface;
            }
            else if (!ReferenceEquals(typeface, current) || scriptChanged)
            {
                segments.Add(new TextSegment(start, index - start, current));
                start = index;
                current = typeface;
                currentScript = TextScript.Common;
            }

            if (script != TextScript.Common)
                currentScript = script;

            index += rune.Utf16SequenceLength;
        }

        if (current is not null && index > start)
            segments.Add(new TextSegment(start, index - start, current));

        return segments;
    }

    /// <summary>The face that draws a character: the run's own, else a fallback that has the glyph.</summary>
    SKTypeface TypefaceFor(int codepoint, SKTypeface primary)
    {
        if (HasGlyph(primary, codepoint))
            return primary;

        if (!this.fallbacksByPrimary.TryGetValue(primary, out var fallbacks))
        {
            fallbacks = new List<SKTypeface>();
            this.fallbacksByPrimary[primary] = fallbacks;
        }

        // Fallbacks already found for this run's font usually cover the next character too: a line of
        // Hindi needs one fallback face, not one search per letter.
        var known = fallbacks.FirstOrDefault(x => HasGlyph(x, codepoint));
        if (known is not null)
            return known;

        if (this.uncovered.Contains((primary, codepoint)))
            return primary;

        var found = this.FindFallback(codepoint, primary);
        if (found is null)
        {
            this.uncovered.Add((primary, codepoint));
            return primary;
        }

        fallbacks.Add(found);
        return found;
    }

    SKTypeface? FindFallback(int codepoint, SKTypeface primary)
    {
        var bold = primary.IsBold;
        var italic = primary.IsItalic;

        if (registry.FindCovering(codepoint, bold, italic) is { } registered)
            return registered;

        SKTypeface? matched;
        try
        {
            matched = SKFontManager.Default.MatchCharacter(primary.FamilyName, primary.FontStyle, null, codepoint);
        }
        catch (Exception)
        {
            return null;
        }

        // WebAssembly's font manager knows no fonts and may hand back an empty or glyphless default.
        if (matched is null || !HasGlyph(matched, codepoint))
        {
            matched?.Dispose();
            return null;
        }

        this.ownedTypefaces.Add(matched);
        return matched;
    }

    SKFont FontFor(SKTypeface typeface, SKFont primary)
    {
        if (ReferenceEquals(typeface, primary.Typeface))
            return primary;

        // A bold run whose fallback face has no bold weight is emboldened, so the CJK in a bold
        // heading is bold too.
        var embolden = primary.Embolden || (primary.Typeface?.IsBold == true && !typeface.IsBold);
        var key = (typeface, primary.Size, embolden);
        if (this.fallbackFonts.TryGetValue(key, out var font))
            return font;

        font = new SKFont(typeface, primary.Size, primary.ScaleX, primary.SkewX)
        {
            Subpixel = primary.Subpixel,
            Edging = primary.Edging,
            Hinting = primary.Hinting,
            Embolden = embolden
        };

        this.fallbackFonts[key] = font;
        return font;
    }

    SKShaper? ShaperFor(SKTypeface? typeface)
    {
        if (typeface is null || !IsHarfBuzzAvailable())
            return null;

        if (this.shapers.TryGetValue(typeface, out var shaper))
            return shaper;

        try
        {
            shaper = new SKShaper(typeface);
        }
        catch (Exception)
        {
            // A face HarfBuzz cannot open (no table data behind it) is drawn unshaped rather than
            // failing the frame.
            shaper = null;
        }

        this.shapers[typeface] = shaper;
        return shaper;
    }

    static bool IsHarfBuzzAvailable()
    {
        if (harfBuzzAvailable is { } known)
            return known;

        try
        {
            using var probe = new HarfBuzzSharp.Buffer();
            harfBuzzAvailable = true;
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or TypeInitializationException or BadImageFormatException)
        {
            harfBuzzAvailable = false;
        }

        return harfBuzzAvailable.Value;
    }

    /// <summary>Whether a face has a glyph for a character.</summary>
    /// <remarks>
    /// SkiaSharp marks the typeface overload obsolete in favour of a font, but coverage is a property
    /// of the face and building an <see cref="SKFont"/> per question would be pure churn.
    /// </remarks>
#pragma warning disable CS0618
    internal static bool HasGlyph(SKTypeface typeface, int codepoint) => typeface.ContainsGlyph(codepoint);
#pragma warning restore CS0618

    /// <summary>A character that belongs to the cluster before it: marks, joiners, selectors.</summary>
    static bool IsAttached(int codepoint, UnicodeCategory category)
        => category is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark
           || codepoint is 0x200C or 0x200D
           || codepoint is >= 0xFE00 and <= 0xFE0F
           || codepoint is >= 0xE0100 and <= 0xE01EF
           || codepoint is >= 0x1F3FB and <= 0x1F3FF;

    /// <summary>Spaces, punctuation and digits: script-neutral, happy to stay in the current piece.</summary>
    static bool IsNeutral(UnicodeCategory category)
        => category is UnicodeCategory.SpaceSeparator
            or UnicodeCategory.DecimalDigitNumber
            or UnicodeCategory.OtherPunctuation
            or UnicodeCategory.DashPunctuation
            or UnicodeCategory.OpenPunctuation
            or UnicodeCategory.ClosePunctuation
            or UnicodeCategory.InitialQuotePunctuation
            or UnicodeCategory.FinalQuotePunctuation
            or UnicodeCategory.ConnectorPunctuation;

    internal enum TextScript
    {
        Common,
        Latin,
        Greek,
        Cyrillic,
        Armenian,
        Hebrew,
        Arabic,
        Syriac,
        Thaana,
        Devanagari,
        Bengali,
        Gurmukhi,
        Gujarati,
        Oriya,
        Tamil,
        Telugu,
        Kannada,
        Malayalam,
        Sinhala,
        Thai,
        Lao,
        Tibetan,
        Myanmar,
        Georgian,
        Hangul,
        Ethiopic,
        Khmer,
        Mongolian,
        Han,
        Other
    }

    /// <summary>
    /// A coarse script for a character — enough to keep HarfBuzz from shaping Devanagari with Latin
    /// rules because the piece happened to start with a Latin letter.
    /// </summary>
    internal static TextScript ScriptOf(int c, UnicodeCategory category)
    {
        return c switch
        {
            < 0x0041 => TextScript.Common,
            <= 0x024F => char.IsLetter((char)c) ? TextScript.Latin : TextScript.Common,
            >= 0x0370 and <= 0x03FF => TextScript.Greek,
            >= 0x0400 and <= 0x052F => TextScript.Cyrillic,
            >= 0x0530 and <= 0x058F => TextScript.Armenian,
            >= 0x0590 and <= 0x05FF => TextScript.Hebrew,
            >= 0x0600 and <= 0x06FF => TextScript.Arabic,
            >= 0x0700 and <= 0x074F => TextScript.Syriac,
            >= 0x0750 and <= 0x077F => TextScript.Arabic,
            >= 0x0780 and <= 0x07BF => TextScript.Thaana,
            >= 0x08A0 and <= 0x08FF => TextScript.Arabic,
            >= 0x0900 and <= 0x097F => TextScript.Devanagari,
            >= 0x0980 and <= 0x09FF => TextScript.Bengali,
            >= 0x0A00 and <= 0x0A7F => TextScript.Gurmukhi,
            >= 0x0A80 and <= 0x0AFF => TextScript.Gujarati,
            >= 0x0B00 and <= 0x0B7F => TextScript.Oriya,
            >= 0x0B80 and <= 0x0BFF => TextScript.Tamil,
            >= 0x0C00 and <= 0x0C7F => TextScript.Telugu,
            >= 0x0C80 and <= 0x0CFF => TextScript.Kannada,
            >= 0x0D00 and <= 0x0D7F => TextScript.Malayalam,
            >= 0x0D80 and <= 0x0DFF => TextScript.Sinhala,
            >= 0x0E00 and <= 0x0E7F => TextScript.Thai,
            >= 0x0E80 and <= 0x0EFF => TextScript.Lao,
            >= 0x0F00 and <= 0x0FFF => TextScript.Tibetan,
            >= 0x1000 and <= 0x109F => TextScript.Myanmar,
            >= 0x10A0 and <= 0x10FF => TextScript.Georgian,
            >= 0x1100 and <= 0x11FF => TextScript.Hangul,
            >= 0x1200 and <= 0x139F => TextScript.Ethiopic,
            >= 0x1780 and <= 0x17FF => TextScript.Khmer,
            >= 0x1800 and <= 0x18AF => TextScript.Mongolian,
            >= 0x1E00 and <= 0x1EFF => TextScript.Latin,
            >= 0x1F00 and <= 0x1FFF => TextScript.Greek,
            >= 0x2E80 and <= 0x2FDF => TextScript.Han,
            >= 0x3040 and <= 0x30FF => TextScript.Han,
            >= 0x3100 and <= 0x312F => TextScript.Han,
            >= 0x3130 and <= 0x318F => TextScript.Hangul,
            >= 0x3400 and <= 0x4DBF => TextScript.Han,
            >= 0x4E00 and <= 0x9FFF => TextScript.Han,
            >= 0xA960 and <= 0xA97F => TextScript.Hangul,
            >= 0xA8E0 and <= 0xA8FF => TextScript.Devanagari,
            >= 0xAC00 and <= 0xD7FF => TextScript.Hangul,
            >= 0xF900 and <= 0xFAFF => TextScript.Han,
            >= 0xFB1D and <= 0xFB4F => TextScript.Hebrew,
            >= 0xFB50 and <= 0xFDFF => TextScript.Arabic,
            >= 0xFE70 and <= 0xFEFF => TextScript.Arabic,
            >= 0x20000 and <= 0x3FFFF => TextScript.Han,
            _ => category is UnicodeCategory.UppercaseLetter or UnicodeCategory.LowercaseLetter or UnicodeCategory.TitlecaseLetter
                or UnicodeCategory.ModifierLetter or UnicodeCategory.OtherLetter
                ? TextScript.Other
                : TextScript.Common
        };
    }

    void ClearLayouts()
    {
        foreach (var layout in this.layouts.Values)
            layout.Dispose();

        this.layouts.Clear();
    }

    /// <summary>Drops everything derived from fonts — called when the measurer's fonts are rebuilt.</summary>
    public void Clear()
    {
        this.ClearLayouts();

        foreach (var font in this.fallbackFonts.Values)
            font.Dispose();

        foreach (var shaper in this.shapers.Values)
            shaper?.Dispose();

        foreach (var typeface in this.ownedTypefaces)
            typeface.Dispose();

        this.fallbackFonts.Clear();
        this.shapers.Clear();
        this.ownedTypefaces.Clear();
        this.fallbacksByPrimary.Clear();
        this.uncovered.Clear();
    }

    public void Dispose() => this.Clear();
}
