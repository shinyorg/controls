namespace Shiny.Maui.Controls.Themes;

/// <summary>
/// The default Shiny Controls theme: a clean, blue-accented neutral palette that ships built into the
/// core package. Applied automatically by <c>UseShinyControls()</c>.
/// </summary>
/// <remarks>
/// Every palette is pinned to a seed of its own and the primary keeps its chroma, so the blue stays
/// the saturated brand blue it has always been rather than TonalSpot's muted chroma 36. Everything
/// else is the builder's defaults — which are this theme.
/// </remarks>
public sealed class BasicTheme : ShinyTheme
{
    /// <summary>Basic's primary seed.</summary>
    public static Microsoft.Maui.Graphics.Color Seed { get; } = Microsoft.Maui.Graphics.Color.FromArgb("#2563EB");

    public BasicTheme() : base("Basic", Seed)
    {
    }

    protected override void Configure(ShinyThemeBuilder theme)
    {
        var s = theme.Scheme;
        s.PreservePrimaryChroma = true;
        s.Secondary = Microsoft.Maui.Graphics.Color.FromArgb("#5B6472");
        s.Tertiary = Microsoft.Maui.Graphics.Color.FromArgb("#7C5CBF");
        s.Neutral = Microsoft.Maui.Graphics.Color.FromArgb("#646B74");
        s.NeutralVariant = Microsoft.Maui.Graphics.Color.FromArgb("#5F6B80");
        s.Error = Microsoft.Maui.Graphics.Color.FromArgb("#DC2626");
        s.Success = Microsoft.Maui.Graphics.Color.FromArgb("#16A34A");
        s.Info = Microsoft.Maui.Graphics.Color.FromArgb("#2563EB");
        s.Warning = Microsoft.Maui.Graphics.Color.FromArgb("#D97706");
        s.Caution = Microsoft.Maui.Graphics.Color.FromArgb("#EA580C");
        s.Critical = Microsoft.Maui.Graphics.Color.FromArgb("#DC2626");
    }
}
