using System.Text.RegularExpressions;
using Shouldly;
using Xunit;
using Xunit.Abstractions;
using Path = System.IO.Path;

namespace Shiny.Blazor.Controls.Tests;

/// <summary>
/// Source scans that keep dark mode from silently regressing.
/// </summary>
/// <remarks>
/// <para>
/// Every bug these cover shared one property: nothing throws, nothing warns, and the control renders
/// perfectly - in light mode. The only way to notice was to look at the thing in dark mode and
/// recognise that a white toolbar was not intentional. A scan is the only cheap guard.
/// </para>
/// <para>
/// These deliberately scan text rather than reflect over the types. A colour default that is wrong
/// is still a valid string, so there is nothing to assert about at runtime - the mistake only exists
/// in the source.
/// </para>
/// </remarks>
public class DarkModeCoverageTests(ITestOutputHelper output)
{
    /// <summary>
    /// A colour-ish <c>[Parameter] string</c> whose default is a literal. These are emitted as inline
    /// styles, so a literal is not a default a theme can override - it beats every stylesheet, for
    /// good. The fix is a <c>var(--shiny-color-…)</c> reference, which still lets a caller pin a value.
    /// </summary>
    static readonly Regex LiteralColourParameterDefault = new(
        @"\[Parameter\]\s+public\s+string\??\s+\w*(?:Color|Colour|Background|Foreground|Tint|Fill|Stroke)\w*\s*\{\s*get;\s*set;\s*\}\s*=\s*""(#|rgb|hsl|white|black)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    /// <summary>
    /// The colour tokens are <c>--shiny-color-*</c>. The short form is not a token, so it falls
    /// through to whatever literal sits beside it and the control never follows the theme - which
    /// looks exactly like a control that was never themed at all.
    /// </summary>
    static readonly Regex WrongTokenPrefix = new(
        @"var\(--shiny-(on-surface|surface|outline|primary|secondary|tertiary|error|background)[,)]",
        RegexOptions.Compiled);

    /// <summary>
    /// A fixed near-black wash is invisible over a dark surface. Hover and pressed states on chrome
    /// whose background the host supplies have to key off <c>currentColor</c> or a token instead.
    /// </summary>
    static readonly Regex FixedBlackWash = new(
        @":(hover|active|focus)[^{]*\{[^}]*background(-color)?\s*:\s*rgba?\(\s*0\s*,\s*0\s*,\s*0\s*[,/]",
        RegexOptions.Compiled | RegexOptions.Singleline);

    /// <summary>
    /// Colours that carry meaning or a hard requirement rather than surface, so they are pinned on
    /// purpose and must stay that way.
    /// </summary>
    static readonly Dictionary<string, string> Exempt = new(StringComparer.OrdinalIgnoreCase)
    {
        ["BarcodeView.razor"] = "a barcode has to be dark-on-light to scan; a themed one does not",
        ["ColorPicker.razor.cs"] = "SelectedColor is a value the user is picking, not chrome",
        ["ColorPickerButton.razor"] = "SelectedColor is a value the user is picking, not chrome",
        ["ImageEditor.razor.cs"] = "draw and text colours are applied to the image, not to chrome",
        ["SignaturePad.razor.cs"] = "ink and paper - the signature is captured as an image, not themed",
        ["SignaturePad.razor.css"] = "the clear chip sits on the pad's white paper, so it agrees with the ink rather than the theme",
        ["SignatureView.razor.cs"] = "ink and paper - the signature is captured as an image, not themed",
        ["SignatureView.razor.css"] = "the guide, placeholder and clear chip sit on the white paper, so they agree with the ink rather than the theme",
        ["RangeSlider.razor.cs"] = "the cold-to-hot ramp is semantic",
        ["Slider.razor.cs"] = "the cold-to-hot ramp is semantic",
        ["LoadingOverlay.razor.cs"] = "a scrim and its white content read the same in both schemes",
        ["Overlay.razor.cs"] = "a scrim reads the same in both schemes",
        ["ProgressBar.razor.cs"] = "the pulse sheen sits on the fill, which is already themed",
        ["ProgressLine.razor.cs"] = "the pulse sheen sits on the fill, which is already themed",
        ["TextEntrySpeechToTextButton.razor"] = "idle green and listening red are semantic",
        ["SchedulerAgendaView.razor"] = "the current-time marker is semantic red; event colours are the app's own",
        ["BorderBeam.razor.cs"] = "the default beam gradient is the effect's identity, the same as Confetti's palette; ColorFrom/ColorTo are the caller's to set",
        ["VideoText.razor.cs"] = "the overlay is the knockout itself - video showing through letters cut out of a sheet - and matches the MAUI default; a caller can pass a token or none",
        ["SchedulerCalendarListView.razor"] = "the default event colour is a brand accent the app overrides per event",
    };

    [Fact]
    public void NoLiteralColourParameterDefaults()
    {
        var offenders = new List<string>();

        foreach (var file in SourceFiles(".razor", ".cs"))
        {
            var name = Path.GetFileName(file);
            if (Exempt.ContainsKey(name))
                continue;

            var text = File.ReadAllText(file);
            foreach (Match match in LiteralColourParameterDefault.Matches(text))
                offenders.Add($"{name}: {Collapse(match.Value)}");
        }

        foreach (var o in offenders)
            output.WriteLine("LITERAL COLOUR DEFAULT: " + o);

        offenders.ShouldBeEmpty(
            "A colour [Parameter] is emitted as an inline style, so a literal default beats every " +
            "stylesheet and cannot be themed away - it is a permanent white toolbar, not a starting " +
            "point. Use \"var(--shiny-color-…)\"; a caller passing a value still pins it. " +
            "If the colour is genuinely semantic (a barcode, a scrim, a picked value), add the file " +
            "to Exempt with the reason.");
    }

    [Fact]
    public void NoWrongThemeTokenPrefix()
    {
        var offenders = new List<string>();

        foreach (var file in SourceFiles(".css", ".razor", ".cs"))
        {
            var lines = File.ReadAllLines(file);
            for (var i = 0; i < lines.Length; i++)
            {
                if (WrongTokenPrefix.IsMatch(lines[i]))
                    offenders.Add($"{Path.GetFileName(file)}:{i + 1}  {lines[i].Trim()}");
            }
        }

        foreach (var o in offenders)
            output.WriteLine("WRONG TOKEN PREFIX: " + o);

        offenders.ShouldBeEmpty(
            "The colour tokens are --shiny-color-*, not --shiny-*. A misspelt custom property is not " +
            "an error: it falls through to the literal fallback beside it and the control silently " +
            "stops following the theme.");
    }

    [Fact]
    public void NoFixedBlackHoverWash()
    {
        var offenders = new List<string>();

        foreach (var file in SourceFiles(".css"))
        {
            var name = Path.GetFileName(file);
            if (Exempt.ContainsKey(name))
                continue;

            var text = File.ReadAllText(file);
            foreach (Match match in FixedBlackWash.Matches(text))
                offenders.Add($"{name}: {Collapse(match.Value)}");
        }

        foreach (var o in offenders)
            output.WriteLine("FIXED BLACK WASH: " + o);

        offenders.ShouldBeEmpty(
            "rgba(0, 0, 0, x) is invisible over a dark surface, so the state simply does not show in " +
            "dark mode. Use color-mix(in srgb, currentColor N%, transparent) - which follows whatever " +
            "the surface's own text colour is - or a surface-container token.");
    }

    /// <summary>
    /// A theme token is never given a hex fallback: <c>var(--shiny-color-primary, #0055D9)</c> becomes
    /// <c>var(--shiny-color-primary)</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The fallback only paints when the theme stylesheet is not linked - and since v2 the theme is
    /// required (it carries the material layer and the motion tokens too). Before this rule there were
    /// ~1,400 of them carrying up to 28 different values for a single token, so a mistyped token name did
    /// not fail loudly: it rendered in whichever 2019-era colour sat beside it.
    /// </para>
    /// <para>
    /// "Theme token" means a custom property shiny-theme.css declares. A component's own knob
    /// (<c>--shiny-notch-surface</c>, <c>--shiny-dialog-floor</c>) is not one; its literal fallback IS
    /// its default and stays.
    /// </para>
    /// </remarks>
    [Fact]
    public void NoHexFallbacksOnThemeTokens()
    {
        var defined = ThemeTokens();
        defined.ShouldNotBeEmpty("shiny-theme.css is the source of the token names");

        var reference = new Regex(@"var\(\s*(--shiny-[a-z0-9-]+)\s*,\s*(#[0-9A-Fa-f]{3,8})\s*\)", RegexOptions.Compiled);
        var offenders = new List<string>();

        foreach (var file in SourceFiles(".css", ".razor", ".cs"))
        {
            var lines = File.ReadAllLines(file);
            for (var i = 0; i < lines.Length; i++)
            {
                offenders.AddRange(reference
                    .Matches(lines[i])
                    .Where(m => defined.Contains(m.Groups[1].Value))
                    .Select(m => $"{Path.GetFileName(file)}:{i + 1}  {m.Value}"));
            }
        }

        foreach (var o in offenders)
            output.WriteLine("HEX FALLBACK: " + o);

        offenders.ShouldBeEmpty(
            "drop the hex fallback on a theme token - write var(--shiny-color-x), not " +
            "var(--shiny-color-x, #hex). The theme is always linked, and a missing token should be " +
            "visible rather than painted in a stale literal.");
    }


    /// <summary>Every custom property the core theme declares.</summary>
    static HashSet<string> ThemeTokens()
    {
        var path = Path.Combine(FindSrcRoot(), "Shiny.Blazor.Controls", "wwwroot", "css", "shiny-theme.css");
        return Regex.Matches(File.ReadAllText(path), @"(--shiny-[a-z0-9-]+)\s*:")
            .Select(m => m.Groups[1].Value)
            .ToHashSet(StringComparer.Ordinal);
    }


    static string Collapse(string value)
    {
        var single = Regex.Replace(value, @"\s+", " ").Trim();
        return single.Length > 120 ? single[..120] + "…" : single;
    }

    static IEnumerable<string> SourceFiles(params string[] extensions)
        => LibraryRoots()
            .SelectMany(root => Directory.EnumerateFiles(root, "*.*", SearchOption.AllDirectories))
            .Where(f =>
                extensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase) &&
                !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") &&
                !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}") &&
                // the theme stylesheets are the source of the tokens, not a consumer of them
                !f.EndsWith("shiny-theme.css", StringComparison.OrdinalIgnoreCase));

    /// <summary>Every shipped Blazor package, so an add-on cannot quietly reintroduce this.</summary>
    static IEnumerable<string> LibraryRoots()
    {
        var src = FindSrcRoot();
        return Directory
            .EnumerateDirectories(src, "Shiny.Blazor.Controls*", SearchOption.TopDirectoryOnly)
            .Where(d => !d.Contains(".Themes.", StringComparison.OrdinalIgnoreCase));
    }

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
