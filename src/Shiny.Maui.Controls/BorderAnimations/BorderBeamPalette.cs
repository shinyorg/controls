namespace Shiny.Maui.Controls;

/// <summary>Ready-made colour sets for <see cref="BorderBeam.Palette"/>. Blazor's <c>BorderBeamPalette</c> carries the same colours.</summary>
public enum BorderBeamPalette
{
    /// <summary>No preset: the beam uses <see cref="BorderBeam.ColorFrom"/> → <see cref="BorderBeam.ColorTo"/>.</summary>
    Default,

    /// <summary>The theme's primary colour shading into its tertiary - follows light/dark and theme switches.</summary>
    Theme,

    /// <summary>Cyan, blue, violet, pink, orange and yellow.</summary>
    Spectrum,

    /// <summary>Light cyan, sky blue and deep blue.</summary>
    Ocean,

    /// <summary>Yellow, orange and rose.</summary>
    Sunset,

    /// <summary>Green, cyan and lavender.</summary>
    Aurora,

    /// <summary>Pale yellow, orange and deep red.</summary>
    Ember,

    /// <summary>Lime, cyan and magenta.</summary>
    Neon
}


/// <summary>The colours behind each <see cref="BorderBeamPalette"/>, head first.</summary>
static class BorderBeamPalettes
{
    static readonly Dictionary<BorderBeamPalette, List<Color>> Sets = new()
    {
        [BorderBeamPalette.Spectrum] = Parse("#22D3EE", "#3B82F6", "#8B5CF6", "#EC4899", "#F97316", "#FACC15"),
        [BorderBeamPalette.Ocean] = Parse("#67E8F9", "#0EA5E9", "#1D4ED8"),
        [BorderBeamPalette.Sunset] = Parse("#FDE047", "#FB923C", "#E11D48"),
        [BorderBeamPalette.Aurora] = Parse("#4ADE80", "#22D3EE", "#A78BFA"),
        [BorderBeamPalette.Ember] = Parse("#FEF08A", "#F97316", "#B91C1C"),
        [BorderBeamPalette.Neon] = Parse("#A3E635", "#22D3EE", "#E879F9")
    };


    /// <summary>The preset's colours, or null for <see cref="BorderBeamPalette.Default"/> and <see cref="BorderBeamPalette.Theme"/>, which the beam resolves itself.</summary>
    public static IReadOnlyList<Color>? Get(BorderBeamPalette palette)
        => Sets.TryGetValue(palette, out var colors) ? colors : null;


    static List<Color> Parse(params string[] hex) => hex.Select(Color.FromArgb).ToList();
}
