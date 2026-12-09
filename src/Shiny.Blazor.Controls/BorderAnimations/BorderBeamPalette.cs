namespace Shiny.Blazor.Controls;

/// <summary>Ready-made colour sets for <see cref="BorderBeam.Palette"/>. MAUI's <c>BorderBeamPalette</c> carries the same colours.</summary>
public enum BorderBeamPalette
{
    /// <summary>No preset: the beam uses <see cref="BorderBeam.ColorFrom"/> → <see cref="BorderBeam.ColorTo"/>.</summary>
    Default,

    /// <summary>The theme's primary colour shading into its tertiary (<c>--shiny-color-primary</c> → <c>--shiny-color-tertiary</c>).</summary>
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
    static readonly Dictionary<BorderBeamPalette, string[]> Sets = new()
    {
        [BorderBeamPalette.Theme] = ["var(--shiny-color-primary)", "var(--shiny-color-tertiary)"],
        [BorderBeamPalette.Spectrum] = ["#22D3EE", "#3B82F6", "#8B5CF6", "#EC4899", "#F97316", "#FACC15"],
        [BorderBeamPalette.Ocean] = ["#67E8F9", "#0EA5E9", "#1D4ED8"],
        [BorderBeamPalette.Sunset] = ["#FDE047", "#FB923C", "#E11D48"],
        [BorderBeamPalette.Aurora] = ["#4ADE80", "#22D3EE", "#A78BFA"],
        [BorderBeamPalette.Ember] = ["#FEF08A", "#F97316", "#B91C1C"],
        [BorderBeamPalette.Neon] = ["#A3E635", "#22D3EE", "#E879F9"]
    };


    /// <summary>The preset's colours, or null for <see cref="BorderBeamPalette.Default"/>.</summary>
    public static IReadOnlyList<string>? Get(BorderBeamPalette palette)
        => Sets.TryGetValue(palette, out var colors) ? colors : null;
}
