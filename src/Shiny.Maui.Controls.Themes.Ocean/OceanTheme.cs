using Microsoft.Maui.Graphics;
using Shiny.Maui.Controls.Themes;

namespace Shiny.Maui.Controls.Themes
{
    /// <summary>
    /// A cool, calm teal/cyan palette inspired by deep water and Nordic tones — soft pillowy corners,
    /// airy spacing and shadows you have to look for.
    /// </summary>
    public sealed class OceanTheme : ShinyTheme
    {
        public OceanTheme() : base("Ocean", Color.FromArgb("#0E7490"))
        {
        }

        protected override void Configure(ShinyThemeBuilder theme)
        {
            var s = theme.Scheme;
            s.PreservePrimaryChroma = true;
            s.Secondary = Color.FromArgb("#0F766E");
            s.Tertiary = Color.FromArgb("#1D4ED8");
            s.Neutral = Color.FromArgb("#656B74");
            s.NeutralVariant = Color.FromArgb("#526F7D");
            s.Error = Color.FromArgb("#BE123C");
            s.Success = Color.FromArgb("#0D9488");
            s.Info = Color.FromArgb("#0891B2");
            s.Warning = Color.FromArgb("#CA8A04");
            s.Caution = Color.FromArgb("#C2410C");
            s.Critical = Color.FromArgb("#BE123C");

            // Pillowy: every corner three-quarters again as round as Material's.
            theme.Shape.Scale = 1.75;

            theme.Type.LineHeightScale = 1.15;
            theme.Type.TrackingOffset = 0.1;

            // Big, soft and faint - depth you notice only when it is gone.
            theme.Elevation.Style = ElevationStyle.Shadow;
            theme.Elevation.Intensity = 0.45;
            theme.Elevation.Softness = 2.5;

            theme.Density.Scale = 1.2;

            theme.Border.Thin = 1;
            theme.Border.Medium = 1.5;
            theme.Border.Thick = 3;
        }
    }
}

namespace Shiny
{
    public static class OceanThemeExtensions
    {
        /// <summary>Apply the Ocean theme (a cool teal/cyan palette, soft corners, airy spacing).</summary>
        public static ShinyControlConfiguration UseOceanTheme(this ShinyControlConfiguration cfg)
            => cfg.UseTheme(new OceanTheme());
    }
}
