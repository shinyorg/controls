using Microsoft.Maui.Graphics;
using Shiny.Maui.Controls.Themes;

namespace Shiny.Maui.Controls.Themes
{
    /// <summary>
    /// A dense, square, phosphor-green console theme — monospace throughout, hard edges, hairline
    /// rings instead of shadows.
    /// </summary>
    public sealed class TerminalTheme : ShinyTheme
    {
        public TerminalTheme() : base("Terminal", Color.FromArgb("#16A34A"))
        {
        }

        /// <summary>
        /// A monospace face every platform ships, so the theme needs no font registered. MAUI takes a
        /// single font alias rather than a CSS stack, so the choice is made per platform at runtime.
        /// </summary>
        public static string SystemMonospaceFont { get; } =
            OperatingSystem.IsIOS() || OperatingSystem.IsMacCatalyst() || OperatingSystem.IsMacOS() ? "Menlo"
            : OperatingSystem.IsWindows() ? "Consolas"
            : "monospace";

        protected override void Configure(ShinyThemeBuilder theme)
        {
            var s = theme.Scheme;
            s.PreservePrimaryChroma = true;
            s.Secondary = Color.FromArgb("#4D7C0F");
            s.Tertiary = Color.FromArgb("#0891B2");
            s.Neutral = Color.FromArgb("#6B7280");
            s.NeutralVariant = Color.FromArgb("#67706B");
            s.Error = Color.FromArgb("#DC2626");
            s.Success = Color.FromArgb("#16A34A");
            s.Info = Color.FromArgb("#0EA5E9");
            s.Warning = Color.FromArgb("#CA8A04");
            s.Caution = Color.FromArgb("#EA580C");
            s.Critical = Color.FromArgb("#DC2626");

            // Square everything, pills included.
            theme.Shape.Scale = 0;
            theme.Shape.Corners["CornerFull"] = 0;

            theme.Type.FontFamily = SystemMonospaceFont;
            theme.Type.MonoFamily = SystemMonospaceFont;
            theme.Type.Scale = 0.95;
            theme.Type.TrackingOffset = 0.2;
            theme.Type.LineHeightScale = 0.95;

            // Nothing floats; the border tokens carry the edges instead.
            theme.Elevation.Style = ElevationStyle.Outline;

            theme.Density.Scale = 0.8;

            theme.Border.Thin = 1;
            theme.Border.Medium = 2;
            theme.Border.Thick = 3;

            theme.State.Hover = 0.12;
            theme.State.Focus = 0.16;
            theme.State.Pressed = 0.18;
            theme.State.Dragged = 0.2;
        }
    }
}

namespace Shiny
{
    public static class TerminalThemeExtensions
    {
        /// <summary>Apply the Terminal theme (a dense, square, phosphor-green console look).</summary>
        /// <remarks>Uses the platform's own monospace face (Menlo, Consolas, monospace), so no font needs registering.</remarks>
        public static ShinyControlConfiguration UseTerminalTheme(this ShinyControlConfiguration cfg)
            => cfg.UseTheme(new TerminalTheme());
    }
}
