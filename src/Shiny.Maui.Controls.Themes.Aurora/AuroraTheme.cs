using Microsoft.Maui.Graphics;
using Shiny.Maui.Controls.Themes;

namespace Shiny.Maui.Controls.Themes
{
    /// <summary>
    /// A vivid violet/cyan theme where depth is light rather than shadow — rounded, bold-weighted, and
    /// everything raised glows.
    /// </summary>
    public sealed class AuroraTheme : ShinyTheme
    {
        public AuroraTheme() : base("Aurora", Color.FromArgb("#8B5CF6"))
        {
        }

        protected override void Configure(ShinyThemeBuilder theme)
        {
            var s = theme.Scheme;
            s.PreservePrimaryChroma = true;
            s.Secondary = Color.FromArgb("#EC4899");
            s.Tertiary = Color.FromArgb("#22D3EE");
            s.Neutral = Color.FromArgb("#6B7280");
            s.NeutralVariant = Color.FromArgb("#6D6A80");
            s.Error = Color.FromArgb("#F43F5E");
            s.Success = Color.FromArgb("#10B981");
            s.Info = Color.FromArgb("#38BDF8");
            s.Warning = Color.FromArgb("#FBBF24");
            s.Caution = Color.FromArgb("#FB923C");
            s.Critical = Color.FromArgb("#F43F5E");

            theme.Shape.Scale = 1.4;

            // +200 puts every role at 600 or more, which MAUI renders as Bold throughout.
            theme.Type.WeightOffset = 200;
            theme.Type.TrackingOffset = -0.1;

            // A halo in the scheme's own primary instead of a drop shadow.
            theme.Elevation.Style = ElevationStyle.Glow;
            theme.Elevation.Intensity = 1.3;
            theme.Elevation.Softness = 1.5;

            theme.Border.Thin = 1;
            theme.Border.Medium = 2;
            theme.Border.Thick = 4;
        }
    }
}

namespace Shiny
{
    public static class AuroraThemeExtensions
    {
        /// <summary>Apply the Aurora theme (a vivid violet/cyan palette that glows instead of casting shadows).</summary>
        public static ShinyControlConfiguration UseAuroraTheme(this ShinyControlConfiguration cfg)
            => cfg.UseTheme(new AuroraTheme());
    }
}
