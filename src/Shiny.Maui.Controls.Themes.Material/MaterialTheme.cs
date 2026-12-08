using Microsoft.Maui.Graphics;
using Shiny.Maui.Controls.Themes;

namespace Shiny.Maui.Controls.Themes
{
    /// <summary>
    /// Material 3, complete: the baseline M3 scheme solved from <c>#6750A4</c> with the TonalSpot
    /// variant, Roboto, the M3 corner scale, tonal elevation and the M3 Expressive motion scheme.
    /// </summary>
    /// <remarks>
    /// <para>Unlike the other packs, nothing is pinned: every palette comes from the one seed by M3's own
    /// rules, so the colours are the ones Material Theme Builder produces for the same seed, variant and
    /// contrast. Use <see cref="MaterialTheme(Color, SchemeVariant, double)"/> for any other seed.</para>
    /// <para>Surfaces use <b>tonal elevation</b>: bars, sheets and menus are surface-container steps
    /// rather than shadows, and only cards and floating surfaces cast M3's level shadows.</para>
    /// <para>The font alias is <c>Roboto</c>. Android ships it; on other platforms register the font
    /// with <c>ConfigureFonts(f =&gt; f.AddFont("Roboto-Regular.ttf", "Roboto"))</c>, or the platform
    /// font is used and everything else about the theme still applies.</para>
    /// </remarks>
    public sealed class MaterialTheme : ShinyTheme
    {
        /// <summary>The M3 baseline seed.</summary>
        public static Color BaselineSeed { get; } = Color.FromArgb("#6750A4");

        readonly double contrast;

        /// <summary>The M3 baseline.</summary>
        public MaterialTheme() : this(BaselineSeed)
        {
        }

        /// <summary>M3 from any seed.</summary>
        public MaterialTheme(Color seed, SchemeVariant variant = SchemeVariant.TonalSpot, double contrast = 0)
            : base("Material", seed, variant)
        {
            this.contrast = contrast;
        }

        protected override void Configure(ShinyThemeBuilder theme)
        {
            theme.Scheme.Contrast = this.contrast;

            // M3's status colours are not part of the spec; these are the Material 2 palette's, which
            // is what Material apps reach for.
            theme.Scheme.Success = Color.FromArgb("#2E7D32");
            theme.Scheme.Info = Color.FromArgb("#1565C0");
            theme.Scheme.Warning = Color.FromArgb("#F9A825");
            theme.Scheme.Caution = Color.FromArgb("#EF6C00");

            // The M3 corner scale is the base ramp itself (4, 8, 12, 16, 28 + the Expressive sizes).
            theme.Shape.Scale = 1;

            theme.Type.FontFamily = "Roboto";

            theme.Elevation.Style = ElevationStyle.Shadow;

            theme.Motion.Scheme = MotionScheme.Expressive;

            // Tonal elevation: depth is a surface-container step, not a shadow.
            theme.Material.Bar = MaterialSpec.Tonal("SurfaceContainer");
            theme.Material.Sheet = MaterialSpec.Tonal("SurfaceContainerLow") with { ShadowLevel = 1 };
            theme.Material.Popover = MaterialSpec.Tonal("SurfaceContainer") with { ShadowLevel = 2 };
            theme.Material.Card = MaterialSpec.Tonal("SurfaceContainerLow") with { ShadowLevel = 1 };
            theme.Material.Control = MaterialSpec.Tonal("SecondaryContainer");
            theme.Material.Scrim = MaterialSpec.Dim("Scrim", 0.32);
        }
    }
}

namespace Shiny
{
    public static class MaterialThemeExtensions
    {
        /// <summary>Apply the Material theme: complete Material 3 from the baseline seed <c>#6750A4</c>.</summary>
        public static ShinyControlConfiguration UseMaterialTheme(this ShinyControlConfiguration cfg)
            => cfg.UseTheme(new MaterialTheme());

        /// <summary>Apply Material 3 from your own seed.</summary>
        public static ShinyControlConfiguration UseMaterialTheme(this ShinyControlConfiguration cfg, Color seed, SchemeVariant variant = SchemeVariant.TonalSpot, double contrast = 0)
            => cfg.UseTheme(new MaterialTheme(seed, variant, contrast));
    }
}
