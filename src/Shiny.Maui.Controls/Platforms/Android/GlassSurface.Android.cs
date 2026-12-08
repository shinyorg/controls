namespace Shiny.Maui.Controls.Infrastructure;

/// <summary>
/// <see cref="GlassSurface"/> is the Apple system-glass primitive, and Android has no system glass, so
/// it reports unsupported here. Android glass is drawn by Shiny instead — a live blurred backdrop with
/// an AGSL optics pass — in <c>AndroidGlassRenderer</c>, which the theme's material layer
/// (<c>ShinyMaterial</c>) picks over this.
/// </summary>
static partial class GlassSurface
{
    static bool PlatformIsSupported() => false;

    static void PlatformApply(VisualElement host, GlassSurfaceOptions options)
    {
    }

    static void PlatformRemove(VisualElement host)
    {
    }
}
