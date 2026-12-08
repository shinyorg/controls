using Microsoft.Maui.Graphics;
using Shiny.Maui.Controls.Themes;

namespace Shiny.Maui.Controls.Themes
{
    /// <summary>
    /// An Apple-style glass theme: every surface role is a translucent pane that blurs and lights
    /// what is behind it, controls are capsules, containers have concentric corners, and depth comes
    /// from the glass's own edge light rather than drop shadows.
    /// </summary>
    /// <remarks>
    /// <para>What "glass" looks like depends on the platform, and the theme is honest about it: iOS 26+
    /// uses the system's own glass views; older iOS a system blur material; Android 12+ and Windows a
    /// blurred backdrop drawn by Shiny; the GTK and AppKit heads without a native renderer a translucent
    /// fill with a drawn rim. See <c>docs/theming/maui.md</c> for the full table.</para>
    /// <para>Under the OS reduce-transparency setting every glass surface becomes its opaque reduced
    /// colour; under increase contrast the rim and wash both strengthen. Neither needs anything from the
    /// app.</para>
    /// <para>The font is the platform's own (SF Pro on Apple platforms), so text follows Dynamic Type
    /// the way native text does.</para>
    /// </remarks>
    public sealed class GlassTheme : ShinyTheme
    {
        /// <summary>The seed: the system blue Apple's own controls use.</summary>
        public static Color DefaultSeed { get; } = Color.FromArgb("#007AFF");

        public GlassTheme() : this(DefaultSeed)
        {
        }

        /// <summary>Glass with your own accent.</summary>
        public GlassTheme(Color accent) : base("Glass", accent)
        {
        }

        protected override void Configure(ShinyThemeBuilder theme)
        {
            // A vivid accent, as system tints are; the neutrals stay TonalSpot's near-grey so the glass
            // takes its colour from the content behind it rather than from the theme.
            theme.Scheme.PreservePrimaryChroma = true;

            // Capsule controls: chips, small controls and buttons run their ends as semicircles. The
            // container corners grow with them so a capsule nested in a card stays concentric with it.
            theme.Shape.Scale = 1.3;
            theme.Component.ButtonShape = "CornerFull";
            theme.Component.ChipShape = "CornerFull";

            // Depth from the glass itself: soft, faint shadows only where something genuinely floats.
            theme.Elevation.Style = ElevationStyle.Shadow;
            theme.Elevation.Intensity = 0.5;
            theme.Elevation.Softness = 2;

            theme.Border.Thin = 0.5;
            theme.Border.Medium = 1;
            theme.Border.Thick = 2;

            theme.Motion.Scheme = MotionScheme.Expressive;
            theme.Motion.GlassPress = new SpringSpec(500, 0.55);
            theme.Motion.GlassMorph = new SpringSpec(300, 0.7);

            var regular = MaterialSpec.Glass(GlassStyle.Regular);
            theme.Material.Bar = regular with { Interactive = true };
            theme.Material.Control = regular with { Interactive = true, BackgroundAlpha = 0.45 };
            theme.Material.Popover = regular with { BackgroundAlpha = 0.6 };
            theme.Material.Card = regular with { BackgroundAlpha = 0.5 };

            // The one surface with a shadow: a sheet floats free of the page.
            theme.Material.Sheet = regular with { BackgroundAlpha = 0.65, ShadowLevel = 2 };

            // A scrim is a dimming layer, not a material - glass behind a modal would blur the page it
            // is meant to merely darken.
            theme.Material.Scrim = MaterialSpec.Dim("Scrim", 0.25);
        }
    }
}

namespace Shiny
{
    public static class GlassThemeExtensions
    {
        /// <summary>Apply the Glass theme: translucent glass on every surface role, capsule controls, glass springs.</summary>
        public static ShinyControlConfiguration UseGlassTheme(this ShinyControlConfiguration cfg)
            => cfg.UseTheme(new GlassTheme());

        /// <summary>Apply the Glass theme with your own accent colour.</summary>
        public static ShinyControlConfiguration UseGlassTheme(this ShinyControlConfiguration cfg, Color accent)
            => cfg.UseTheme(new GlassTheme(accent));
    }
}
