namespace Shiny.Blazor.Controls;

/// <summary>
/// Data record describing a menu item used by <see cref="FabMenu"/>.
/// <para>
/// Renders as one filled capsule ("pill") holding the label and the icon, with the icon on the edge
/// nearest the main FAB so every icon sits on the FAB's axis. An item with no <see cref="Text"/>
/// collapses to a plain circle of <see cref="Size"/>.
/// </para>
/// </summary>
public class FabMenuItem
{
    public string? Icon { get; set; }
    public string? Text { get; set; }

    internal const string DefaultFabBackgroundColor = "var(--shiny-color-primary, #0055D9)";

    /// <summary>Fill of the pill.</summary>
    public string FabBackgroundColor { get; set; } = DefaultFabBackgroundColor;

    /// <summary>
    /// Colour of the label and of glyph/SVG icons. Unset, it is the theme on-primary over the theme
    /// primary fill, and white over a <see cref="FabBackgroundColor"/> of your own.
    /// </summary>
    public string? TextColor { get; set; }

    /// <summary>No longer used: the pill is a single fill, <see cref="FabBackgroundColor"/>.</summary>
    [Obsolete("The FabMenuItem pill is one fill now - set FabBackgroundColor (and TextColor) instead.")]
    public string? LabelBackgroundColor { get; set; }

    /// <summary>Outline stroke of the pill. Defaults to the theme outline-variant hairline.</summary>
    public string? BorderColor { get; set; }

    /// <summary>Outline thickness of the pill. 0 (the default) draws none.</summary>
    public double BorderThickness { get; set; }

    /// <summary>Pill height - and the diameter when the item has no <see cref="Text"/>.</summary>
    public double Size { get; set; } = 44;

    public double IconSize { get; set; } = 20;
    public double FontSize { get; set; } = 14;
    public bool HasShadow { get; set; } = true;
    public object? Tag { get; set; }
}
